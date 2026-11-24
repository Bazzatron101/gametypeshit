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
