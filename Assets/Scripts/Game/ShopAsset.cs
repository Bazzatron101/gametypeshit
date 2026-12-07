using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Authoring asset for one store that buys duplicates (ticket 22). Stores stand around the
    /// world; each pays its own share of an item's value. The guild's, in the hub, is the easiest to
    /// reach and pays the least.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Shop", fileName = "NewShop")]
    public sealed class ShopAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField, Tooltip("Where the store stands in the world (the hub's centre is set on the Hub asset)")] private Vector3 position;
        [SerializeField, Min(0.5f), Tooltip("How close a player stands to trade")] private float radius = 2.5f;
        [SerializeField, Range(1, 100), Tooltip("The share of an item's sell value this store pays")] private int sellPercent = 100;
        [SerializeField, Tooltip("Potions this store sells (ticket 142)")] private PotionAsset[] stock = new PotionAsset[0];
        [SerializeField, Tooltip("Food this store sells (ticket 119)")] private FoodAsset[] foodStock = new FoodAsset[0];
        [SerializeField, Tooltip("Camping gear this store sells (ticket 119)")] private CampingGearAsset[] gearStock = new CampingGearAsset[0];
        [SerializeField, Tooltip("Ingredients this market sells (ticket 133), at each one's price")] private MaterialDefinitionAsset[] ingredientStock = new MaterialDefinitionAsset[0];
        [SerializeField, Tooltip("This store repairs camping gear for gold (ticket 119)")] private bool repairs;

        [Header("A business that sells (ticket 172)")]
        [SerializeField, Tooltip("A business in a settlement: it stands at its building's counter (its id is the settlement and the building's key, such as Sciacca/smithy), sells its wares by day and is shut at night")] private bool business;
        [SerializeField, Tooltip("What it sells, by item id: any item (materials, ingredients, gear, potions, food, camping gear, scrolls)")] private string[] wares = new string[0];
        [SerializeField, Min(1), Tooltip("What it charges, as a percentage of an item's value: 100 is its value, 150 half as much again")] private int buyPercent = 150;
        [SerializeField, Range(0f, 24f)] private float opensHour = 7f;
        [SerializeField, Range(0f, 24f)] private float closesHour = 20f;

        public bool Business => business;
        public System.Collections.Generic.IReadOnlyList<string> Wares => wares ?? new string[0];
        public int BuyPercent => buyPercent;

        /// <summary>For editor tooling (ticket 172): a business's list, prices and hours.</summary>
        public void SetBusiness(string[] sold, int chargePercent, int payPercent, float opens = 7f, float closes = 20f)
        {
            business = true;
            wares = sold ?? new string[0];
            buyPercent = chargePercent;
            sellPercent = payPercent;
            opensHour = opens;
            closesHour = closes;
        }

        public System.Collections.Generic.IReadOnlyList<FoodAsset> FoodStock => foodStock;
        public System.Collections.Generic.IReadOnlyList<CampingGearAsset> GearStock => gearStock;
        public bool Repairs => repairs;
        public System.Collections.Generic.IReadOnlyList<MaterialDefinitionAsset> IngredientStock => ingredientStock;

        /// <summary>For editor tooling (ticket 133).</summary>
        public void SetIngredientStock(MaterialDefinitionAsset[] ingredients) => ingredientStock = ingredients ?? new MaterialDefinitionAsset[0];

        /// <summary>For editor tooling (ticket 119).</summary>
        public void SetOutfitting(FoodAsset[] food, CampingGearAsset[] gear, bool repairsGear)
        {
            foodStock = food ?? new FoodAsset[0];
            gearStock = gear ?? new CampingGearAsset[0];
            repairs = repairsGear;
        }

        /// <summary>For editor tooling (ticket 142): the potions on sale.</summary>
        public void SetStock(PotionAsset[] potions) => stock = potions ?? new PotionAsset[0];
        public System.Collections.Generic.IReadOnlyList<PotionAsset> Stock => stock;

        public string Id => id;
        public string DisplayName => displayName;

        public ShopDefinition ToDefinition()
        {
            var shop = new ShopDefinition { Id = id, Name = displayName, Position = new Vec3(position.x, 0f, position.z), Radius = radius, SellPercent = sellPercent };
            foreach (var potion in stock ?? new PotionAsset[0]) if (potion != null) shop.Stock.Add(potion.Id);
            foreach (var food in foodStock ?? new FoodAsset[0]) if (food != null) shop.Stock.Add(food.Id);
            foreach (var kit in gearStock ?? new CampingGearAsset[0]) if (kit != null) shop.Stock.Add(kit.Id);
            foreach (var ingredient in ingredientStock ?? new MaterialDefinitionAsset[0]) if (ingredient != null) shop.Stock.Add(ingredient.Id);
            shop.Repairs = repairs;
            shop.Business = business;
            if (business)
            {
                shop.Wares.AddRange((wares ?? new string[0]).Where(w => !string.IsNullOrEmpty(w)));
                shop.BuyPercent = buyPercent;
                shop.OpensHour = opensHour;
                shop.ClosesHour = closesHour;
            }
            return shop;
        }

        /// <summary>For editor tooling that creates stores in code.</summary>
        public void Set(string shopId, string shopName, Vector3 at, float reach, int percent)
        {
            id = shopId;
            displayName = shopName;
            position = at;
            radius = reach;
            sellPercent = percent;
        }
    }
}
