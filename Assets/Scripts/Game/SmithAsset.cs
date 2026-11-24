using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one smith (ticket 130): where they stand and the recipes they know.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Smith", fileName = "NewSmith")]
    public sealed class SmithAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private Vector3 position;
        [SerializeField, Min(0.5f)] private float radius = 2.5f;
        [SerializeField, Tooltip("The recipes this smith knows")] private GearRecipeAsset[] recipes = new GearRecipeAsset[0];

        public string Id => id;
        public System.Collections.Generic.IReadOnlyList<GearRecipeAsset> Recipes => recipes;

        public SmithDefinition ToDefinition()
        {
            var smith = new SmithDefinition { Id = id, Name = displayName, Position = new Vec3(position.x, 0f, position.z), Radius = radius };
            foreach (var recipe in recipes ?? new GearRecipeAsset[0]) if (recipe != null) smith.RecipeIds.Add(recipe.Id);
            return smith;
        }

        /// <summary>For editor tooling that creates smiths in code.</summary>
        public void Set(string smithId, string name, Vector3 at, float reach, GearRecipeAsset[] known)
        {
            id = smithId;
            displayName = name;
            position = at;
            radius = reach;
            recipes = known;
        }
    }
}
