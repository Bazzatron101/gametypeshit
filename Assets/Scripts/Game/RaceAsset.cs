using System;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Authoring asset for an enemy race (ticket 63): a family of enemies, such as the Goblins or the Beasts, with a
    /// shared placeholder look and shared weaknesses. Enemy and boss assets name their race. The simulation sees a
    /// plain <see cref="RaceDefinition"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Race", fileName = "NewRace")]
    public sealed class RaceAsset : ScriptableObject
    {
        [Serializable]
        public struct TagDamage
        {
            [Tooltip("A skill tag, such as fire or holy")] public string tag;
            [Min(0), Tooltip("How much of a hit with this tag it takes: 150 is half as much again, 50 is half")] public int percent;
        }

        [SerializeField, Tooltip("Stable, unique id. Snapshots carry it; never rename it")] private string id = "race";
        [SerializeField] private string displayName = "Race";

        [Header("Look (placeholder)")]
        [SerializeField, Tooltip("Its enemies' body colour")] private Color bodyColor = Color.white;
        [SerializeField, Tooltip("Stretches the usual body: x across, y up, z along. 1 each is the usual shape")] private Vector3 bodyShape = Vector3.one;

        [Header("Drops (ticket 129)")]
        [SerializeField, Tooltip("The material id its enemies drop: about 1 kill in 4, every elite, 3 to 5 from a boss. Empty for none")] private string specialMaterialId = "";

        [SerializeField, Tooltip("The ingredient its enemies drop (ticket 133): about 1 kill in 3, every elite, 2 or 3 from a boss. Empty for none")] private string ingredientId = "";
        [SerializeField, Tooltip("A rare ingredient only elites and bosses drop (ticket 133). Empty for none")] private string rareIngredientId = "";

        [Header("Weaknesses")]
        [SerializeField, Tooltip("Tags it takes more (or less) damage from. Unlisted tags do the usual damage")] private TagDamage[] tagDamage = new TagDamage[0];

        public string Id => id;
        public string SpecialMaterialId => specialMaterialId;
        public string IngredientId => ingredientId;
        public string RareIngredientId => rareIngredientId;

        /// <summary>For editor tooling (ticket 133).</summary>
        public void SetIngredients(string common, string rare)
        {
            ingredientId = common ?? "";
            rareIngredientId = rare ?? "";
        }

        /// <summary>For editor tooling (ticket 129).</summary>
        public void SetSpecialMaterial(string materialId) => specialMaterialId = materialId ?? "";
        public string DisplayName => displayName;
        public Color BodyColor => bodyColor;
        public Vector3 BodyShape => bodyShape;

        public RaceDefinition ToDefinition()
        {
            var race = new RaceDefinition
            {
                Id = id, Name = displayName, SpecialMaterialId = string.IsNullOrEmpty(specialMaterialId) ? null : specialMaterialId,
                IngredientId = string.IsNullOrEmpty(ingredientId) ? null : ingredientId, RareIngredientId = string.IsNullOrEmpty(rareIngredientId) ? null : rareIngredientId,
                ColorR = bodyColor.r, ColorG = bodyColor.g, ColorB = bodyColor.b,
                BodyWidth = bodyShape.x, BodyHeight = bodyShape.y, BodyLength = bodyShape.z,
            };
            foreach (var entry in tagDamage ?? new TagDamage[0]) race.TagDamage.Add(new RaceTagDamage(entry.tag, entry.percent));
            return race;
        }

        /// <summary>For editor tooling that creates races in code.</summary>
        public void Set(string raceId, string name, Color color, Vector3 shape, TagDamage[] damage)
        {
            id = raceId;
            displayName = name;
            bodyColor = color;
            bodyShape = shape;
            tagDamage = damage ?? new TagDamage[0];
        }

        /// <summary>The colour a <see cref="RaceDefinition"/> gives its enemies' bodies.</summary>
        public static Color ColorOf(RaceDefinition race) => new Color(race.ColorR, race.ColorG, race.ColorB);
    }
}
