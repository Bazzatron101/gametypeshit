using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Authoring asset for an elite (ticket 68): a named, tougher version of an ordinary enemy. Gates list the elites
    /// that may turn up in them. The simulation sees a plain <see cref="EliteDefinition"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Elite", fileName = "NewElite")]
    public sealed class EliteDefinitionAsset : ScriptableObject
    {
        [SerializeField, Tooltip("Stable, unique id. Snapshots carry it; never rename it")] private string id = "elite";
        [SerializeField, Tooltip("The name over its head, such as \"Grimfang, Pack Leader\"")] private string displayName = "Elite";
        [SerializeField, Tooltip("The ordinary enemy it is an elite of. Must be in the game content's enemies")] private EnemyDefinitionAsset basedOn;

        [Header("Multipliers (100 is the base enemy's)")]
        [SerializeField, Min(100)] private int healthPercent = 300;
        [SerializeField, Min(100)] private int damagePercent = 150;
        [SerializeField, Min(100), Tooltip("Drawn this much bigger, and this much taller to jump over")] private int sizePercent = 140;

        [Header("Reward")]
        [SerializeField, Min(0), Tooltip("XP on top of the base enemy's")] private int bonusXp = 50;
        [SerializeField, Tooltip("On defeat, each player present draws one, as from a gate's clear pool")] private ModifierDefinitionAsset[] lootModifiers = new ModifierDefinitionAsset[0];
        [SerializeField, Tooltip("Gear it can drop. Each piece must also be in the game content's gear list")] private GearDefinitionAsset[] lootGear = new GearDefinitionAsset[0];

        [Header("Look (placeholder)")]
        [SerializeField, Tooltip("Its aura and nameplate colour")] private Color auraColor = new Color(1f, 0.78f, 0.2f);

        public string Id => id;
        public string DisplayName => displayName;
        public EnemyDefinitionAsset BasedOn => basedOn;
        public Color AuraColor => auraColor;

        /// <param name="enemies">The content's one definition per enemy asset, so a gate's spawn and the elite's base are the same enemy.</param>
        /// <param name="gear">Gear already made for this config, so the drops and the gear list share definitions.</param>
        public EliteDefinition ToDefinition(Dictionary<ScriptableObject, EnemyDefinition> enemies, Dictionary<GearDefinitionAsset, GearDefinition> gear = null)
        {
            var elite = new EliteDefinition
            {
                Id = id, Name = displayName,
                BasedOn = basedOn != null ? EncounterAsset.Shared(enemies, basedOn) : null,
                HealthPercent = healthPercent, DamagePercent = damagePercent, SizePercent = sizePercent, BonusXp = bonusXp,
                AuraR = auraColor.r, AuraG = auraColor.g, AuraB = auraColor.b,
            };
            foreach (var modifier in lootModifiers ?? new ModifierDefinitionAsset[0])
                if (modifier != null) elite.Loot.Add(modifier.ToDefinition());
            foreach (var piece in lootGear ?? new GearDefinitionAsset[0])
                if (piece != null) elite.Loot.Add(piece.ToDefinition(gear));
            return elite;
        }

        /// <summary>The colour an <see cref="EliteDefinition"/>'s aura and nameplate are drawn in.</summary>
        public static Color AuraColorOf(EliteDefinition elite) => new Color(elite.AuraR, elite.AuraG, elite.AuraB);
    }
}
