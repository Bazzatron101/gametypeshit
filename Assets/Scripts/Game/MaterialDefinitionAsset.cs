using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one crafting material (ticket 127). The simulation only sees the plain <see cref="MaterialDefinition"/>.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Material Definition", fileName = "NewMaterial")]
    public sealed class MaterialDefinitionAsset : ScriptableObject, IItemIcon
    {
        [SerializeField, Tooltip("Stable, unique id. Never change it once players have it.")] private string id = "";
        [SerializeField, Tooltip("Shown beside its name on every screen (ticket 152). Empty = no picture, just its frame.")] private Texture2D icon;
        [SerializeField] private string displayName = "";
        [SerializeField, TextArea] private string description = "";
        [SerializeField, Tooltip("The rank this material belongs to (\"E\", \"C\", \"A\"): the lowest rank of the band it is found in")] private string tier = "E";
        [SerializeField, Min(1), Tooltip("Gold a store paying full value gives for one")] private int sellValue = 5;

        [SerializeField, Tooltip("An ingredient for cooking (ticket 133)")] private bool isIngredient;
        [SerializeField, Tooltip("Gathered at overworld spots (ticket 133)")] private bool gathered;
        [SerializeField, Min(0), Tooltip("Gold a market charges for one; 0 = not sold")] private int price;

        public string Id => id;

        /// <summary>The picture shown beside its name (ticket 152). Presentation only.</summary>
        public Texture2D Icon => icon;

        /// <summary>For editor tooling that makes placeholder icons in code.</summary>
        public void SetIcon(Texture2D picture) => icon = picture;
        public bool IsIngredient => isIngredient;

        /// <summary>For editor tooling (ticket 133).</summary>
        public void SetIngredient(bool gatheredAtSpots, int marketPrice)
        {
            isIngredient = true;
            gathered = gatheredAtSpots;
            price = marketPrice;
        }
        public string DisplayName => displayName;
        public string Tier => tier;

        public MaterialDefinition ToDefinition() => new MaterialDefinition
        {
            Id = id, Name = displayName, Description = description, Tier = tier, SellValue = sellValue, IsIngredient = isIngredient, Gathered = gathered, Price = price,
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
