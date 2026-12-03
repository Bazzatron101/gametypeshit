using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one potion (ticket 142). The simulation only sees the plain <see cref="PotionDefinition"/>.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Potion", fileName = "NewPotion")]
    public sealed class PotionAsset : ScriptableObject, IItemIcon
    {
        [SerializeField, Tooltip("Stable, unique id")] private string id = "";
        [SerializeField, Tooltip("Shown beside its name on every screen (ticket 152). Empty = no picture, just its frame.")] private Texture2D icon;
        [SerializeField] private string displayName = "";
        [SerializeField, Range(1, 100), Tooltip("The share of maximum mana one potion restores")] private int manaPercent = 25;
        [SerializeField, Min(0), Tooltip("Gold a market asks for one")] private int price = 50;

        public string Id => id;

        /// <summary>The picture shown beside its name (ticket 152). Presentation only.</summary>
        public Texture2D Icon => icon;

        /// <summary>For editor tooling that makes placeholder icons in code.</summary>
        public void SetIcon(Texture2D picture) => icon = picture;

        public PotionDefinition ToDefinition() => new PotionDefinition { Id = id, Name = displayName, ManaPercent = manaPercent, Price = price };

        /// <summary>For editor tooling that creates potions in code.</summary>
        public void Set(string potionId, string name, int percent, int gold)
        {
            id = potionId;
            displayName = name;
            manaPercent = percent;
            price = gold;
        }
    }
}
