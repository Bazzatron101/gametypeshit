using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The first gear recipes and the guild town's smith (ticket 130): one recipe for every piece of gear in the game, with materials of its rank
    /// (E-tier for Common and Rare pieces, C-tier for Epic, starmetal for Legendary), a race's special material from Rare up, and a fee that grows
    /// with the piece's rarity. The guild smith knows the Common, Rare and Epic ones; the Legendary weapons' recipes are found only (ticket 145).
    /// Made once per piece; after that the Inspector's values stand. Numbers are first guesses.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private static readonly string[] SpecialMaterials = { "goblin-trinket", "wolf-pelt", "boar-tusk", "bone-dust", "rotten-ichor", "fish-scale", "mermaid-pearl", "dragon-scale" };

        private static (string id, int count)[] RecipeMaterials(GearSlot slot, Rarity rarity, int index)
        {
            var upper = rarity >= Rarity.Epic;
            var t = upper ? "c" : "e";
            var metal = rarity == Rarity.Legendary ? "starmetal" : upper ? "steel" : "iron";
            var parts = new List<(string, int)>();
            switch (slot)
            {
                case GearSlot.Weapon: parts.Add((metal, 3)); parts.Add(("wood-" + t, 2)); break;
                case GearSlot.Head: parts.Add((metal, 2)); parts.Add(("hide-" + t, 1)); break;
                case GearSlot.Body: parts.Add((metal, 3)); parts.Add(("hide-" + t, 2)); parts.Add(("herb-" + t, 1)); break;
                case GearSlot.Hands: parts.Add((metal, 2)); parts.Add(("fibre-" + t, 1)); break;
                case GearSlot.Feet: parts.Add((metal, 2)); parts.Add(("hide-" + t, 1)); parts.Add(("stone-" + t, 1)); break;
                default: parts.Add(("stone-" + t, 2)); parts.Add(("fibre-" + t, 1)); break; // a trinket
            }
            if (rarity >= Rarity.Rare) parts.Add((SpecialMaterials[index % SpecialMaterials.Length], 1));
            if (rarity == Rarity.Legendary) parts.Add(("steel", 2));
            return parts.ToArray();
        }

        private static int FeeOf(Rarity rarity) => rarity switch { Rarity.Common => 50, Rarity.Rare => 120, Rarity.Epic => 300, _ => 800 };

        private static void MakeCrafting(GameContentAsset content, HubAsset hub)
        {
            var recipes = new List<GearRecipeAsset>();
            var pieces = content.Gear.Where(g => g != null).OrderBy(g => g.Id, System.StringComparer.Ordinal).ToList();
            for (var i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                var parts = RecipeMaterials(piece.Slot, piece.Rarity, i).Select(p => new GearRecipeAsset.Part { material = content.Materials.First(m => m != null && m.Id == p.id), count = p.count }).ToArray();
                recipes.Add(GetOrCreate<GearRecipeAsset>("GearRecipes", piece.DisplayName + " Recipe", a => a.Set("recipe-" + piece.Id, piece, parts, FeeOf(piece.Rarity), piece.Rarity == Rarity.Legendary)));
            }
            var taught = recipes.Where(r => !r.FoundOnly).ToArray();
            var smith = GetOrCreate<SmithAsset>("Smiths", "Guild Smith", a =>
            {
                var centre = hub.ToDefinition().Centre;
                a.Set("guild-smith", "Guild Smith", new Vector3(centre.X + 7f, 0f, centre.Z - 5f), 2.5f, taught);
            });
            if (content.ForgeTuning == null) content.SetForgeTuning(GetOrCreateSingle<ForgeTuningAsset>(DataFolder + "/ForgeTuning.asset")); // ticket 146
            content.SetCrafting(WithEveryProjectAsset(content.GearRecipes, recipes), WithEveryProjectAsset(content.Smiths, new[] { smith }));
        }
    }
}
