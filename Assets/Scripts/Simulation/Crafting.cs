using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// A gear recipe (ticket 130): a piece, the materials it takes and a small gold fee. Most belong to a town's smith; some are found around the
    /// map (ticket 145) and then work at any smith.
    /// </summary>
    public sealed class GearRecipeDefinition
    {
        public string Id { get; set; } = "";

        /// <summary>The authored piece it makes; the copy comes out at a rarity rolled from the crafter's experience, Luck and forge score.</summary>
        public string OutputGearId { get; set; } = "";

        public List<RecipeIngredient> Materials { get; } = new List<RecipeIngredient>();

        /// <summary>Gold the craft costs on top of the materials.</summary>
        public int Fee { get; set; }

        /// <summary>No smith teaches it: it is only found (ticket 145).</summary>
        public bool FoundOnly { get; set; }
    }

    /// <summary>A town's smith (ticket 130): where they stand, and the recipes they know.</summary>
    public sealed class SmithDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public Vec3 Position { get; set; }
        public float Radius { get; set; } = 2.5f;
        public List<string> RecipeIds { get; } = new List<string>();
    }

    /// <summary>A hunter crafted a piece (ticket 130). <see cref="GearId"/> is the copy made, or null when the forge score ruined it.</summary>
    public sealed class ItemCrafted : SimulationEvent
    {
        public PlayerId Player { get; }
        public string RecipeId { get; }
        public string GearId { get; }
        public bool IsRuined => GearId == null;

        public ItemCrafted(int tick, PlayerId player, string recipeId, string gearId) : base(tick)
        {
            Player = player;
            RecipeId = recipeId;
            GearId = gearId;
        }
    }

    /// <summary>
    /// Crafting (ticket 130, ADR 0029): at a smith, out of a gate, pay a recipe's materials and fee and a copy of its piece comes out at a random
    /// rarity. The craft command is <c>craft:RECIPE:SCORE</c> on the sell command's text, the score being the forge minigame's 0 to 100 (ticket 146;
    /// until it lands the screen sends 50). The odds start at the drop odds and move to the crafted odds over a character's first crafts; Luck
    /// tips them as it tips drops; a good score doubles the Epic and Legendary chances, a poor one halves them, a terrible one ruins the piece.
    /// Everything is whole numbers, and the roll is a hash, so the host's roll is everyone's.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        public const int OddsScale = 10000;

        public IReadOnlyList<GearRecipeDefinition> GearRecipes => _config.GearRecipes ?? Array.Empty<GearRecipeDefinition>();
        public IReadOnlyList<SmithDefinition> Smiths => _config.Smiths ?? Array.Empty<SmithDefinition>();

        public GearRecipeDefinition GearRecipeById(string id) => GearRecipes.FirstOrDefault(r => r != null && r.Id == id);

        /// <summary>The smith this player stands at, or null. Never inside a gate.</summary>
        public SmithDefinition SmithInReach(PlayerId id)
        {
            if (_gate != null) return null;
            var at = FindPlayer(id).Position;
            foreach (var smith in Smiths)
                if (Flat(at - smith.Position).Length <= smith.Radius) return smith;
            return null;
        }

        /// <summary>Whether this hunter has found the recipe (ticket 145): it then works at any smith.</summary>
        public bool HasFoundGearRecipe(PlayerId id, string recipeId) => FindPlayer(id).KnownGearRecipes.Contains(recipeId);

        /// <summary>The recipes this hunter can make at <paramref name="smith"/>: the smith's own and any they have found.</summary>
        public IReadOnlyList<GearRecipeDefinition> RecipesAt(PlayerId id, SmithDefinition smith)
        {
            var player = FindPlayer(id);
            return GearRecipes.Where(r => r != null && (smith.RecipeIds.Contains(r.Id) || player.KnownGearRecipes.Contains(r.Id))).ToList();
        }

        /// <summary>A forge score under this ruins the piece (ticket 130).</summary>
        public int RuinScoreBelow => _config.RarityOdds.RuinScoreBelow;

        /// <summary>How many crafts this hunter has made (ruined ones too).</summary>
        public int CraftCount(PlayerId id) => FindPlayer(id).CraftCount;

        private void ValidateCrafting()
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var recipe in GearRecipes)
            {
                if (recipe == null || string.IsNullOrWhiteSpace(recipe.Id)) throw new ArgumentException("A gear recipe has no Id.", nameof(_config));
                void Require(bool ok, string problem)
                {
                    if (!ok) throw new ArgumentException($"Gear recipe '{recipe.Id}': {problem}", nameof(_config));
                }
                Require(ids.Add(recipe.Id), "is defined twice.");
                Require(!recipe.Id.Contains(':'), "its id may not contain a colon.");
                Require(GearById(recipe.OutputGearId) != null && !recipe.OutputGearId.Contains('#'), $"it makes '{recipe.OutputGearId}', which is not one of the game's pieces.");
                Require(recipe.Materials.Count > 0, "needs no materials.");
                foreach (var m in recipe.Materials)
                {
                    Require(MaterialById(m.MaterialId) is { IsIngredient: false }, $"'{m.MaterialId}' is not a crafting material.");
                    Require(m.Count >= 1, $"uses none of '{m.MaterialId}'.");
                }
                Require(recipe.Fee >= 0, "its fee is negative.");
            }
            var smithIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var smith in Smiths)
            {
                if (smith == null || string.IsNullOrWhiteSpace(smith.Id)) throw new ArgumentException("A smith has no Id.", nameof(_config));
                if (!smithIds.Add(smith.Id)) throw new ArgumentException($"Smith '{smith.Id}' is defined twice.", nameof(_config));
                if (!(smith.Radius > 0f)) throw new ArgumentException($"Smith '{smith.Id}': Radius must be positive.", nameof(_config));
                foreach (var recipeId in smith.RecipeIds)
                    if (GearRecipeById(recipeId) == null) throw new ArgumentException($"Smith '{smith.Id}' knows recipe '{recipeId}', which is not in the game.", nameof(_config));
            }
        }

        /// <summary>
        /// The chance of each rarity (Common first) for the player's next craft with this forge score, out of <see cref="OddsScale"/>. Empty-handed
        /// of any crafts they match the drop odds; at the full experience, the crafted odds. A score under the ruin line has no odds (all zero).
        /// </summary>
        public int[] CraftOdds(PlayerId id, int score) => CraftOdds(FindPlayer(id), score);

        private int[] CraftOdds(Player player, int score)
        {
            var odds = _config.RarityOdds;
            var result = new int[RarityOddsDefinition.TierCount];
            if (score < odds.RuinScoreBelow) return result;
            var experience = Math.Min(Math.Max(0, player.CraftCount), odds.CraftsForFullExperience);
            var luck = DropLuck(player);
            var weights = new long[RarityOddsDefinition.TierCount];
            long total = 0;
            for (var tier = 0; tier < weights.Length; tier++)
            {
                var weight = (long)odds.BaseWeights[tier] * (odds.CraftsForFullExperience - experience) + (long)odds.CraftedWeights[tier] * experience; // a straight line between the two
                weight = weight * (100 + tier * luck * odds.LuckBonusPercent) / 100; // Luck tips the odds as it tips drops
                weights[tier] = weight;
                total += weight;
            }
            for (var tier = 0; tier < weights.Length; tier++) result[tier] = (int)(weights[tier] * OddsScale / total);
            result[0] += OddsScale - result.Sum(); // whatever rounding left goes to Common

            // The forge score scales the Epic and Legendary chances: x2 at 100, x1 to x2 from 50 up, x0.5 under 50. The change comes from, or goes back to, Common then Rare.
            var multiplier = score >= 100 ? 200 : score >= 50 ? 100 + (score - 50) * 2 : 50;
            var rareTop = result[(int)Rarity.Epic] + result[(int)Rarity.Legendary];
            var epic = result[(int)Rarity.Epic] * multiplier / 100;
            var legendary = result[(int)Rarity.Legendary] * multiplier / 100;
            var change = epic + legendary - rareTop;
            if (change > 0)
            {
                var fromCommon = Math.Min(change, result[0]);
                var fromRare = Math.Min(change - fromCommon, result[(int)Rarity.Rare]);
                if (fromCommon + fromRare < change) // nothing left to take from: the top tiers take what there is
                {
                    var room = rareTop + fromCommon + fromRare;
                    epic = rareTop == 0 ? 0 : epic * room / (epic + legendary);
                    legendary = room - epic;
                }
                result[0] -= fromCommon;
                result[(int)Rarity.Rare] -= fromRare;
            }
            else result[0] += -change;
            result[(int)Rarity.Epic] = epic;
            result[(int)Rarity.Legendary] = legendary;
            result[0] += OddsScale - result.Sum();
            return result;
        }

        /// <summary>The rarities the smith will make a piece at when paid, cheapest first (never Legendary, ticket 131).</summary>
        public static readonly Rarity[] SmithRarities = { Rarity.Common, Rarity.Rare, Rarity.Epic };

        /// <summary>The command text for paying the smith: <c>smith:recipe:Rarity</c>.</summary>
        public static string SmithCommand(string recipeId, Rarity rarity) => $"smith:{recipeId}:{rarity}";

        /// <summary>What the smith charges in gold, besides the materials, for the recipe at a rarity; -1 for a rarity the smith will not make.</summary>
        public int SmithPrice(GearRecipeDefinition recipe, Rarity rarity)
        {
            var odds = _config.RarityOdds;
            long common = (long)recipe.Fee * odds.SmithFeeMultiplier;
            var price = rarity == Rarity.Common ? common : rarity == Rarity.Rare ? common * odds.SmithRareMultiplier : rarity == Rarity.Epic ? common * odds.SmithEpicMultiplier : -1;
            return (int)Math.Min(int.MaxValue, price);
        }

        /// <summary>The smith makes it (ticket 131): the materials and the price in gold, a copy at exactly the chosen rarity. It is not a craft of the hunter's own: no experience, no forge.</summary>
        private bool TrySmithCommand(Player player, string text, int tick)
        {
            if (!text.StartsWith("smith:", StringComparison.Ordinal)) return false;
            var parts = text.Substring(6).Split(':');
            var recipe = parts.Length == 2 ? GearRecipeById(parts[0]) : null;
            var smith = SmithInReach(player.Id);
            if (recipe == null || smith == null || !player.IsAlive || !Enum.TryParse<Rarity>(parts[1], out var rarity) || Array.IndexOf(SmithRarities, rarity) < 0) return true;
            if (!smith.RecipeIds.Contains(recipe.Id) && !player.KnownGearRecipes.Contains(recipe.Id)) return true;
            var price = SmithPrice(recipe, rarity);
            if (price < 0 || player.Gold < price || !recipe.Materials.All(m => player.Materials.TryGetValue(m.MaterialId, out var have) && have >= m.Count)) return true;

            foreach (var m in recipe.Materials) TakeMaterial(player, m.MaterialId, m.Count);
            player.Gold -= price;
            var gear = GearVariant(GearById(recipe.OutputGearId), rarity);
            if (player.Bag.Contains(gear)) player.Duplicates.Add(gear);
            else GainGear(player, gear, tick);
            _events.Add(new ItemCrafted(tick, player.Id, recipe.Id, gear.Id));
            return true;
        }

        /// <summary>The craft command <c>craft:recipe:score</c>; false when the text is not one.</summary>
        private bool TryCraftCommand(Player player, string text, int tick)
        {
            if (TrySmithCommand(player, text, tick)) return true;
            if (!text.StartsWith("craft:", StringComparison.Ordinal)) return false;
            var parts = text.Substring(6).Split(':');
            var recipe = parts.Length == 2 ? GearRecipeById(parts[0]) : null;
            var smith = SmithInReach(player.Id);
            if (recipe == null || smith == null || !player.IsAlive || !int.TryParse(parts[1], out var score)) return true;
            score = Math.Clamp(score, 0, 100);
            if (!smith.RecipeIds.Contains(recipe.Id) && !player.KnownGearRecipes.Contains(recipe.Id)) return true;
            if (player.Gold < recipe.Fee || !recipe.Materials.All(m => player.Materials.TryGetValue(m.MaterialId, out var have) && have >= m.Count)) return true;

            var roll = Mix((uint)tick, (uint)player.Id.Value, (uint)player.CraftCount + 90210u);
            player.CraftCount = (int)Math.Min(int.MaxValue, (long)player.CraftCount + 1); // a ruined craft counts too
            if (score < _config.RarityOdds.RuinScoreBelow)
            {
                // Ruined: half the materials (rounded up) are lost; the rest and the fee stay with the hunter.
                foreach (var m in recipe.Materials) TakeMaterial(player, m.MaterialId, (m.Count + 1) / 2);
                _events.Add(new ItemCrafted(tick, player.Id, recipe.Id, null));
                return true;
            }

            var odds = CraftOdds(player, score);
            var point = (int)(roll % OddsScale);
            var rarity = Rarity.Common;
            var running = 0;
            for (var tier = 0; tier < odds.Length; tier++)
            {
                running += odds[tier];
                if (point < running) { rarity = (Rarity)tier; break; }
            }
            foreach (var m in recipe.Materials) TakeMaterial(player, m.MaterialId, m.Count);
            player.Gold -= recipe.Fee;
            var gear = GearVariant(GearById(recipe.OutputGearId), rarity);
            if (player.Bag.Contains(gear)) player.Duplicates.Add(gear); // another of the same copy kind: one to sell
            else GainGear(player, gear, tick);
            _events.Add(new ItemCrafted(tick, player.Id, recipe.Id, gear.Id));
            return true;
        }

        private static void TakeMaterial(Player player, string materialId, int count)
        {
            var left = player.Materials[materialId] - count;
            if (left <= 0) player.Materials.Remove(materialId); else player.Materials[materialId] = left;
        }
    }
}
