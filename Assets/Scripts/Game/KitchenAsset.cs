using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one inn kitchen (ticket 134): where it stands, and the recipes its keeper sells.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Kitchen", fileName = "NewKitchen")]
    public sealed class KitchenAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private Vector3 position;
        [SerializeField, Min(0.5f)] private float radius = 2.5f;
        [SerializeField, Tooltip("Recipes the keeper teaches for gold")] private MealRecipeAsset[] recipesForSale = new MealRecipeAsset[0];

        public string Id => id;
        public System.Collections.Generic.IReadOnlyList<MealRecipeAsset> RecipesForSale => recipesForSale;

        public KitchenDefinition ToDefinition()
        {
            var kitchen = new KitchenDefinition { Id = id, Name = displayName, Position = new Vec3(position.x, 0f, position.z), Radius = radius };
            foreach (var recipe in recipesForSale ?? new MealRecipeAsset[0]) if (recipe != null) kitchen.RecipesForSale.Add(recipe.Id);
            return kitchen;
        }

        /// <summary>For editor tooling that creates kitchens in code.</summary>
        public void Set(string kitchenId, string name, Vector3 at, float reach, MealRecipeAsset[] sale)
        {
            id = kitchenId;
            displayName = name;
            position = at;
            radius = reach;
            recipesForSale = sale;
        }
    }
}
