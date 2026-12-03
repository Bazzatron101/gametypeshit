using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one meal recipe (ticket 134).</summary>
    [CreateAssetMenu(menuName = "Hunter System/Meal Recipe", fileName = "NewRecipe")]
    public sealed class MealRecipeAsset : ScriptableObject, IItemIcon
    {
        [System.Serializable]
        public struct Part
        {
            public MaterialDefinitionAsset ingredient;
            [Min(1)] public int count;
        }

        [System.Serializable]
        public struct Buff
        {
            public Stat stat;
            [Min(1)] public int amount;
        }

        [SerializeField, Tooltip("Stable, unique id. No @ or : in it.")] private string id = "";

        [SerializeField, Tooltip("Shown beside its name on every screen (ticket 152). Empty = no picture, just its frame.")] private Texture2D icon;
        [SerializeField] private string displayName = "";
        [SerializeField] private Part[] ingredients = new Part[0];
        [SerializeField, Min(1), Tooltip("Servings one cook makes; each is one ration at camp")] private int servings = 2;
        [SerializeField, Tooltip("One or two stats the meal raises")] private Buff[] buff = new Buff[0];
        [SerializeField, Tooltip("Every hunter knows it from the start")] private bool knownFromStart;
        [SerializeField, Min(0), Tooltip("Gold an inn keeper charges to teach it")] private int price;

        public string Id => id;

        /// <summary>The picture shown beside its name (ticket 152). Presentation only.</summary>
        public Texture2D Icon => icon;

        /// <summary>For editor tooling that makes placeholder icons in code.</summary>
        public void SetIcon(Texture2D picture) => icon = picture;
        public string DisplayName => displayName;

        public MealRecipeDefinition ToDefinition()
        {
            var recipe = new MealRecipeDefinition { Id = id, Name = displayName, Servings = servings, KnownFromStart = knownFromStart, Price = price };
            foreach (var part in ingredients ?? new Part[0])
                if (part.ingredient != null) recipe.Ingredients.Add(new RecipeIngredient { MaterialId = part.ingredient.Id, Count = part.count });
            foreach (var b in buff ?? new Buff[0]) recipe.Buff.Add(new StatBonus(b.stat, b.amount));
            return recipe;
        }

        /// <summary>For editor tooling that creates recipes in code.</summary>
        public void Set(string recipeId, string name, Part[] parts, int servingCount, Buff[] buffs, bool known, int gold)
        {
            id = recipeId;
            displayName = name;
            ingredients = parts;
            servings = servingCount;
            buff = buffs;
            knownFromStart = known;
            price = gold;
        }
    }
}
