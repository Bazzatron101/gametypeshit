using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>Food (ticket 119): bought at stores, stacks in the bag, keeps forever, and is spent at camp for rations.</summary>
    public sealed class FoodDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";

        /// <summary>How many rations one item counts as.</summary>
        public int Rations { get; set; } = 1;

        public int Price { get; set; } = 10;

        /// <summary>A cooked meal (ticket 134): its buff, already raised for the cook's experience. Empty for plain food.</summary>
        public List<StatBonus> Buff { get; } = new List<StatBonus>();

        public bool IsMeal { get; set; }
    }

    /// <summary>
    /// Camping gear (ticket 119): a kit with a condition (100 when new) that wears each time the party camps. Better kits wear more slowly.
    /// A trader repairs it for gold.
    /// </summary>
    public sealed class CampingGearDefinition
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";

        /// <summary>Condition points lost each time the party camps with it.</summary>
        public int WearPerCamp { get; set; } = 10;

        /// <summary>Gold to repair one point of condition.</summary>
        public int RepairCostPerPoint { get; set; } = 1;

        public int Price { get; set; } = 100;
    }

    /// <summary>One copy of a camping kit a hunter carries, with its condition (0 to 100).</summary>
    public readonly struct CampKitState
    {
        public readonly string Id;
        public readonly int Condition;

        public CampKitState(string id, int condition)
        {
            Id = id;
            Condition = condition;
        }
    }

    public sealed partial class SimulationWorld
    {
        public const int NewKitCondition = 100;

        public IReadOnlyList<FoodDefinition> Foods => _config.Foods ?? Array.Empty<FoodDefinition>();
        public IReadOnlyList<CampingGearDefinition> CampingGear => _config.CampingGear ?? Array.Empty<CampingGearDefinition>();

        public FoodDefinition FoodById(string id) => Foods.FirstOrDefault(f => f != null && f.Id == id) ?? MealAsFood(id); // a meal is food (ticket 134)
        public CampingGearDefinition CampingGearById(string id) => CampingGear.FirstOrDefault(g => g != null && g.Id == id);

        /// <summary>How many of a food the player carries.</summary>
        public int FoodCount(PlayerId player, string foodId) => FindPlayer(player).FoodStacks.TryGetValue(foodId ?? "", out var n) ? n : 0;

        /// <summary>Gives the player food at the start of the next tick (a test, a reward). Host only.</summary>
        public void GrantFood(PlayerId id, string foodId, int count)
        {
            if (FoodById(foodId) == null) throw new ArgumentException($"There is no food '{foodId}'.", nameof(foodId));
            var player = FindPlayer(id);
            Enqueue(tick => AddFood(player, foodId, count));
        }

        /// <summary>Gives the player a new camping kit at the start of the next tick. Host only.</summary>
        public void GrantCampingKit(PlayerId id, string kitId, int condition = NewKitCondition)
        {
            if (CampingGearById(kitId) == null) throw new ArgumentException($"There is no camping gear '{kitId}'.", nameof(kitId));
            var player = FindPlayer(id);
            Enqueue(tick => player.CampKits.Add(new CampKit { Id = kitId, Condition = Math.Clamp(condition, 0, NewKitCondition) }));
        }

        private static void AddFood(Player player, string foodId, int count)
        {
            if (count <= 0) return;
            player.FoodStacks.TryGetValue(foodId, out var have);
            player.FoodStacks[foodId] = (int)Math.Min(int.MaxValue, (long)have + count);
        }

        /// <summary>Rations the whole party carries: everything anyone carries counts (ticket 119). Away players' packs do not.</summary>
        public int PartyRations()
        {
            long total = 0;
            foreach (var player in _players)
            {
                if (player.Away) continue;
                foreach (var pair in player.FoodStacks) total += (long)pair.Value * (FoodById(pair.Key)?.Rations ?? 0);
            }
            return (int)Math.Min(int.MaxValue, total);
        }

        /// <summary>
        /// Takes <paramref name="rations"/> from the party's food, if it has that many (the camp, ticket 120, calls this): the worst food first,
        /// from the lowest player id up, an item at a time, so an item that overshoots is still eaten whole. False, taking nothing, with too little.
        /// </summary>
        public bool TakeRations(int rations)
        {
            if (rations <= 0) return true;
            if (PartyRations() < rations) return false;
            var needed = rations;
            foreach (var player in _players.OrderBy(p => p.Id.Value))
            {
                if (player.Away) continue;
                foreach (var food in HeldFoods(player).OrderBy(f => f.IsMeal).ThenBy(f => f.Rations).ThenBy(f => f.Id, StringComparer.Ordinal)) // plain food first: meals are kept for their buffs
                {
                    while (needed > 0 && player.FoodStacks.TryGetValue(food.Id, out var have) && have > 0)
                    {
                        if (have == 1) player.FoodStacks.Remove(food.Id); else player.FoodStacks[food.Id] = have - 1;
                        needed -= food.Rations;
                    }
                }
                if (needed <= 0) return true;
            }
            return needed <= 0;
        }

        /// <summary>The foods in the player's pack: the bought kinds and any cooked meals they carry (ticket 134).</summary>
        private IEnumerable<FoodDefinition> HeldFoods(Player player) =>
            Foods.Where(f => f != null).Concat(player.FoodStacks.Keys.Where(k => !Foods.Any(f => f != null && f.Id == k)).Select(FoodById).Where(f => f != null)).ToList();

        /// <summary>The camping kit in the best condition that anyone present carries, or null. Ties go to the lower player id.</summary>
        public (PlayerId owner, CampKitState kit)? BestCampKit()
        {
            (PlayerId owner, CampKitState kit)? best = null;
            foreach (var player in _players.OrderBy(p => p.Id.Value))
            {
                if (player.Away) continue;
                foreach (var kit in player.CampKits)
                    if (best == null || kit.Condition > best.Value.kit.Condition) best = (player.Id, new CampKitState(kit.Id, kit.Condition));
            }
            return best;
        }

        /// <summary>The camp uses the best kit in the party; only that piece wears (ticket 119). Returns the condition it was in, or -1 with no kit.</summary>
        public int WearBestCampKit()
        {
            CampKit worn = null;
            foreach (var player in _players.OrderBy(p => p.Id.Value))
            {
                if (player.Away) continue;
                foreach (var kit in player.CampKits)
                    if (worn == null || kit.Condition > worn.Condition) worn = kit;
            }
            if (worn == null) return -1;
            var before = worn.Condition;
            var wear = CampingGearById(worn.Id)?.WearPerCamp ?? 0;
            worn.Condition = Math.Max(0, worn.Condition - wear);
            return before;
        }

        /// <summary>The buy command: one of an item the store in reach stocks (a potion, food or a camping kit), for its price.</summary>
        private bool TryBuy(Player player, string text)
        {
            if (!text.StartsWith("buy:", StringComparison.Ordinal)) return false;
            var shop = ShopInReach(player.Id);
            var id = text.Substring(4);
            if (shop == null || !shop.Stock.Contains(id)) return true;
            var potion = PotionById(id);
            var food = FoodById(id);
            var kit = CampingGearById(id);
            var ingredient = MaterialById(id);
            var price = potion?.Price ?? food?.Price ?? kit?.Price ?? (ingredient != null && ingredient.IsIngredient && ingredient.Price > 0 ? ingredient.Price : -1);
            if (price < 0 || player.Gold < price) return true;
            player.Gold -= price;
            if (ingredient != null && potion == null && food == null && kit == null) { AddMaterial(player, id, 1); return true; } // an ingredient from the market (ticket 133)
            if (potion != null) AddPotions(player, id, 1);
            else if (food != null) AddFood(player, id, 1);
            else player.CampKits.Add(new CampKit { Id = id, Condition = NewKitCondition });
            return true;
        }

        /// <summary>What repairing the kit at <paramref name="index"/> in the player's pack costs now, or 0.</summary>
        public int RepairCost(PlayerId id, int index)
        {
            var player = FindPlayer(id);
            if (index < 0 || index >= player.CampKits.Count) return 0;
            var kit = player.CampKits[index];
            return (NewKitCondition - kit.Condition) * (CampingGearById(kit.Id)?.RepairCostPerPoint ?? 0);
        }

        /// <summary>The repair command (<c>repair:N</c>, the Nth kit; <c>repair:all</c>): at a store that repairs, for gold.</summary>
        private bool TryRepair(Player player, string text)
        {
            if (!text.StartsWith("repair:", StringComparison.Ordinal)) return false;
            var shop = ShopInReach(player.Id);
            if (shop == null || !shop.Repairs) return true;
            var which = text.Substring(7);
            for (var i = 0; i < player.CampKits.Count; i++)
            {
                if (which != "all" && which != i.ToString()) continue;
                var cost = RepairCost(player.Id, i);
                if (cost <= 0 || player.Gold < cost) continue;
                player.Gold -= cost;
                player.CampKits[i].Condition = NewKitCondition;
            }
            return true;
        }
    }
}
