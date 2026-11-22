using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one crafting material (ticket 127). The simulation only sees the plain <see cref="MaterialDefinition"/>.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Material Definition", fileName = "NewMaterial")]
    public sealed class MaterialDefinitionAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id. Never change it once players have it.")] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField, TextArea] private string description = "";
        [SerializeField, Tooltip("The rank this material belongs to (\"E\", \"C\", \"A\"): the lowest rank of the band it is found in")] private string tier = "E";
        [SerializeField, Min(1), Tooltip("Gold a store paying full value gives for one")] private int sellValue = 5;

        public string Id => id;
        public string DisplayName => displayName;
        public string Tier => tier;

        public MaterialDefinition ToDefinition() => new MaterialDefinition
        {
            Id = id, Name = displayName, Description = description, Tier = tier, SellValue = sellValue,
        };

        /// <summary>For editor tooling that creates materials in code.</summary>
        public void Set(string materialId, string name, string materialTier, int value, string text)
        {
            id = materialId;
            displayName = name;
            tier = materialTier;
            sellValue = value;
            description = text;
        }
    }
}
