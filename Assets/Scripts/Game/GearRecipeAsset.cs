using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one gear recipe (ticket 130): the piece it makes, its materials and its fee.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Gear Recipe", fileName = "NewGearRecipe")]
    public sealed class GearRecipeAsset : ScriptableObject
    {
        [System.Serializable]
        public struct Part
        {
            public MaterialDefinitionAsset material;
            [Min(1)] public int count;
        }

        [SerializeField, Tooltip("Stable, unique id. No colon in it.")] private string id = "";
        [SerializeField, Tooltip("The piece it makes; the copy's rarity is rolled")] private GearDefinitionAsset output;
        [SerializeField] private Part[] materials = new Part[0];
        [SerializeField, Min(0), Tooltip("Gold on top of the materials")] private int fee;
        [SerializeField, Tooltip("No smith teaches it; it is only found around the map (ticket 145)")] private bool foundOnly;

        public string Id => id;
        public GearDefinitionAsset Output => output;
        public bool FoundOnly => foundOnly;

        public GearRecipeDefinition ToDefinition()
        {
            var recipe = new GearRecipeDefinition { Id = id, OutputGearId = output != null ? output.Id : "", Fee = fee, FoundOnly = foundOnly };
            foreach (var part in materials ?? new Part[0])
                if (part.material != null) recipe.Materials.Add(new RecipeIngredient { MaterialId = part.material.Id, Count = part.count });
            return recipe;
        }

        /// <summary>For editor tooling that creates recipes in code.</summary>
        public void Set(string recipeId, GearDefinitionAsset piece, Part[] parts, int gold, bool found)
        {
            id = recipeId;
            output = piece;
            materials = parts;
            fee = gold;
            foundOnly = found;
        }
    }
}
