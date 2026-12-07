using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>Why a shop would not sell (ticket 172).</summary>
    public enum PurchaseRefusal : byte
    {
        /// <summary>It is night: the shop is shut.</summary>
        Shut = 1,

        /// <summary>The hunter has too little gold.</summary>
        NotEnoughGold = 2,

        /// <summary>The hunter's bag is full (gear), or the stack is at its most (materials, potions, food).</summary>
        BagFull = 3,

        /// <summary>The hunter already has that piece of gear: each piece is kept once.</summary>
        AlreadyOwned = 4,
    }

    /// <summary>A hunter bought something at a business (ticket 172).</summary>
    public sealed class WareBought : SimulationEvent
    {
        public PlayerId Player { get; }
        public string ShopId { get; }
        public string ItemId { get; }
        public int Gold { get; }

        public WareBought(int tick, PlayerId player, string shopId, string itemId, int gold) : base(tick)
        {
            Player = player;
            ShopId = shopId;
            ItemId = itemId;
            Gold = gold;
        }
    }

    /// <summary>A business would not sell (ticket 172): the screen says why.</summary>
    public sealed class PurchaseRefused : SimulationEvent
    {
        public PlayerId Player { get; }
        public string ShopId { get; }
        public string ItemId { get; }
        public PurchaseRefusal Reason { get; }

        public PurchaseRefused(int tick, PlayerId player, string shopId, string itemId, PurchaseRefusal reason) : base(tick)
        {
            Player = player;
            ShopId = shopId;
            ItemId = itemId;
            Reason = reason;
        }

        /// <summary>What the screen says.</summary>
        public string Message => Reason switch
        {
            PurchaseRefusal.Shut => "The shop is shut for the night.",
            PurchaseRefusal.NotEnoughGold => "You have too little gold.",
            PurchaseRefusal.BagFull => "Your bag is full.",
            PurchaseRefusal.AlreadyOwned => "You already have one.",
            _ => "It is not for sale.",
        };
    }

    /// <summary>
    /// Businesses that sell (ticket 172, ADR 0016): each shop, smithy, inn, chapel, market stall and trade building has a keeper behind its
    /// counter by day and its own hand-authored list of wares, each priced at the item's value times the shop's own buy share. Buying is the
    /// host's: gold is taken and the item put in the bag, or the purchase is refused with the reason. At night the shop is shut.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        /// <summary>Whether <paramref name="shop"/> trades now: a business only between its hours (ticket 172); any other store always.</summary>
        public bool ShopIsOpen(ShopDefinition shop)
        {
            if (shop == null) return false;
            if (!shop.Business) return true;
            var hour = HourOfDay;
            return shop.OpensHour <= shop.ClosesHour ? hour >= shop.OpensHour && hour < shop.ClosesHour : hour >= shop.OpensHour || hour < shop.ClosesHour;
        }

        /// <summary>
        /// The gold <paramref name="shop"/> asks for one <paramref name="itemId"/> (ticket 172): the item's value (what a store paying in full gives
        /// for it, or its own price for potions, food and camping gear) times the shop's buy share, rounded down, at least 1. -1 when it is no item.
        /// </summary>
        public int WarePrice(ShopDefinition shop, string itemId)
        {
            if (shop == null) throw new ArgumentNullException(nameof(shop));
            var value = ItemValue(itemId);
            return value < 0 ? -1 : Math.Max(1, (int)((long)value * shop.BuyPercent / 100));
        }

        private int ItemValue(string itemId)
        {
            if (itemId == null) return -1;
            var loot = LootById(itemId);
            if (loot != null) return loot.SellValue;
            var potion = PotionById(itemId);
            if (potion != null) return potion.Price;
            var food = FoodById(itemId);
            if (food != null) return food.Price;
            var kit = CampingGearById(itemId);
            return kit != null ? kit.Price : -1;
        }

        /// <summary>The buy action at the business in reach (ticket 172): the host decides, takes the gold and fills the bag, or says why not.</summary>
        private void TryBuyWare(Player player, string itemId, int tick)
        {
            var shop = ShopInReach(player.Id);
            if (shop == null || !shop.Business || itemId == null || !shop.Wares.Contains(itemId) || !player.IsAlive) return;
            void Refuse(PurchaseRefusal why) => _events.Add(new PurchaseRefused(tick, player.Id, shop.Id, itemId, why));
            if (!ShopIsOpen(shop)) { Refuse(PurchaseRefusal.Shut); return; }
            var price = WarePrice(shop, itemId);
            if (price < 0) return;
            if (player.Gold < price) { Refuse(PurchaseRefusal.NotEnoughGold); return; }

            var gear = GearById(itemId);
            var material = MaterialById(itemId);
            var potion = PotionById(itemId);
            var food = FoodById(itemId);
            var kit = CampingGearById(itemId);
            var scroll = ScrollById(itemId);
            var limit = Math.Max(1, _config.StackLimit);
            if (gear != null)
            {
                if (player.Bag.Any(g => g.Id == gear.Id)) { Refuse(PurchaseRefusal.AlreadyOwned); return; }
                if (player.Bag.Count >= _config.BagCapacity) { Refuse(PurchaseRefusal.BagFull); return; }
                player.Bag.Add(gear);
            }
            else if (material != null)
            {
                if (player.Materials.TryGetValue(itemId, out var have) && have >= limit) { Refuse(PurchaseRefusal.BagFull); return; }
                AddMaterial(player, itemId, 1);
            }
            else if (potion != null)
            {
                if (player.PotionStacks.TryGetValue(itemId, out var have) && have >= limit) { Refuse(PurchaseRefusal.BagFull); return; }
                AddPotions(player, itemId, 1);
            }
            else if (food != null)
            {
                if (player.FoodStacks.TryGetValue(itemId, out var have) && have >= limit) { Refuse(PurchaseRefusal.BagFull); return; }
                AddFood(player, itemId, 1);
            }
            else if (kit != null)
            {
                if (player.CampKits.Count >= _config.BagCapacity) { Refuse(PurchaseRefusal.BagFull); return; }
                player.CampKits.Add(new CampKit { Id = itemId, Condition = NewKitCondition });
            }
            else if (scroll != null)
            {
                if (player.Scrolls.Count >= _config.BagCapacity) { Refuse(PurchaseRefusal.BagFull); return; }
                player.Scrolls.Add(scroll);
            }
            else return;
            player.Gold -= price;
            _events.Add(new WareBought(tick, player.Id, shop.Id, itemId, price));
        }

        /// <summary>Ticket 172: a business's wares are all items the game has, and its buy share is at least 1%.</summary>
        private void ValidateBusinesses()
        {
            foreach (var shop in Shops)
            {
                if (shop == null || !shop.Business) continue;
                if (shop.BuyPercent < 1) throw new ArgumentException($"Shop '{shop.Id}': BuyPercent must be at least 1 (it is {shop.BuyPercent}).", nameof(_config));
                foreach (var id in shop.Wares)
                    if (ItemValue(id) < 0) throw new ArgumentException($"Shop '{shop.Id}' sells '{id}', which is no item.", nameof(_config));
            }
        }
    }
}
