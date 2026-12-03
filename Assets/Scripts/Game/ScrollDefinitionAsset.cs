using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>Authoring asset for one scroll (ticket 113). The simulation only sees the plain <see cref="ScrollDefinition"/>.</summary>
    [CreateAssetMenu(menuName = "Hunter System/Scroll Definition", fileName = "NewScroll")]
    public sealed class ScrollDefinitionAsset : ScriptableObject, IItemIcon
    {
        [SerializeField, Tooltip("Stable, unique id. Saves name scrolls by it.")] private string id = "";
        [SerializeField, Tooltip("Shown beside its name on every screen (ticket 152). Empty = no picture, just its frame.")] private Texture2D icon;
        [SerializeField] private string displayName = "";
        [SerializeField, TextArea] private string description = "";
        [SerializeField, Tooltip("The skill reading it teaches")] private SkillDefinitionAsset skill;
        [SerializeField, Tooltip("Classes that can read it. With no specialties named too, empty means any class")] private ClassDefinitionAsset[] classes = new ClassDefinitionAsset[0];
        [SerializeField, Tooltip("Specialty ids that can read it, whatever their class")] private string[] specialties = new string[0];
        [SerializeField, Tooltip("How often it drops from a gate's list (ticket 114): Rare for a scroll any class can read")] private Rarity rarity = Rarity.Common;
        [SerializeField, Min(1), Tooltip("Gold a store paying full value gives for a duplicate")] private int sellValue = 50;

        public string Id => id;

        /// <summary>The picture shown beside its name (ticket 152). Presentation only.</summary>
        public Texture2D Icon => icon;

        /// <summary>For editor tooling that makes placeholder icons in code.</summary>
        public void SetIcon(Texture2D picture) => icon = picture;
        public Rarity Rarity => rarity;
        public bool IsLocked => (classes != null && classes.Length > 0) || (specialties != null && specialties.Length > 0);

        /// <summary>For editor tooling (ticket 114).</summary>
        public void SetRarity(Rarity value) => rarity = value;
        public string DisplayName => displayName;
        public SkillDefinitionAsset Skill => skill;

        public ScrollDefinition ToDefinition(System.Collections.Generic.Dictionary<ScrollDefinitionAsset, ScrollDefinition> made)
        {
            if (made == null) return ToDefinition();
            if (!made.TryGetValue(this, out var definition)) made[this] = definition = ToDefinition();
            return definition;
        }

        public ScrollDefinition ToDefinition() => new ScrollDefinition
        {
            Id = id,
            Name = displayName,
            Description = description,
            SellValue = sellValue,
            Rarity = rarity,
            SkillId = skill != null ? skill.Id : "",
            ClassIds = classes.Where(c => c != null).Select(c => c.Id).ToArray(),
            SpecialtyIds = (string[])specialties.Clone(),
        };

        /// <summary>For editor tooling that creates scrolls in code.</summary>
        public void Set(string scrollId, string name, string text, SkillDefinitionAsset teaches, ClassDefinitionAsset[] classLock, string[] specialtyLock, int value, Rarity dropRarity = Rarity.Common)
        {
            rarity = dropRarity;
            id = scrollId;
            displayName = name;
            description = text;
            skill = teaches;
            classes = classLock ?? new ClassDefinitionAsset[0];
            specialties = specialtyLock ?? new string[0];
            sellValue = value;
        }
    }
}
