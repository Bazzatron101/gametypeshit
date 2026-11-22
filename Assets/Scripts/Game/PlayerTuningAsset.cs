using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The player's core combat numbers: tick rate, health, movement, light and heavy attacks, the
    /// dodge and soft lock-on. One asset, listed in <see cref="GameContentAsset"/>, so every scene
    /// plays by the same rules and tuning made in one place shows up everywhere.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Player Tuning", fileName = "PlayerTuning")]
    public sealed class PlayerTuningAsset : ScriptableObject
    {
        [SerializeField, Min(1)] private int tickRate = 60;
        [SerializeField, Min(0f)] private float playerMoveSpeed = 5f;
        [SerializeField, Min(1)] private int playerMaxHealth = 100;
        [SerializeField, Range(0, 100), Tooltip("Move speed while charging a skill, as a percentage of normal")] private int chargeMoveSpeedPercent = 40;
        [SerializeField, Min(0f), Tooltip("A hold shorter than this is a tap: the charge only builds after it")] private float chargeTapGraceSeconds = 0.15f;

        [Header("Mana and recovery (ticket 118)")]
        [SerializeField, Min(0), Tooltip("Mana with no Intelligence above the start")] private int playerMaxMana = 100;
        [SerializeField, Min(0f), Tooltip("Out of a gate, health and mana refill fully over this many seconds. 0 turns it off.")] private float outOfGateRefillSeconds = 5f;
        [SerializeField, Range(1, 100), Tooltip("A revive brings a hunter back at this percentage of their health, and with no mana")] private int reviveHealthPercent = 50;

        [Header("Camping (ticket 120)")]
        [SerializeField, Range(0, 100), Tooltip("A kit at or above this condition makes a good camp")] private int goodGearPercent = 30;
        [SerializeField, Range(1, 100), Tooltip("Damage a hunter keeps after a camp with a worn kit, until the next camp")] private int wornGearDamagePercent = 85;
        [SerializeField, Range(1, 100), Tooltip("Damage a hunter keeps after a camp with no kit at all")] private int noGearDamagePercent = 70;
        [SerializeField, Range(0, 100), Tooltip("With no kit, the share of the heal and mana refill they get (after the food share)")] private int noGearHealingPercent = 50;

        [Header("Fatigue (ticket 121)")]
        [SerializeField, Min(0f), Tooltip("Minutes a party can be awake in a gate before fatigue. 0 turns it off")] private float awakeLimitMinutes = 20f;
        [SerializeField, Range(1, 100), Tooltip("Damage a fatigued hunter keeps")] private int fatigueDamagePercent = 70;
        [SerializeField, Range(100, 400), Tooltip("A fatigued hunter's dodge recovery as a percentage of the usual time (150 is half as long again)")] private int fatigueDodgeRecoveryPercent = 150;

        [Header("Sprint and jump")]
        [SerializeField, Range(100, 300), Tooltip("Holding sprint: move speed as a percentage of walking")] private int sprintSpeedPercent = 160;
        [SerializeField, Min(0.1f), Tooltip("A base jump's peak, in metres: keep it below every enemy's height (classes raise it)")] private float jumpHeight = 0.9f;
        [SerializeField, Min(0.2f), Tooltip("Take-off to landing")] private float jumpSeconds = 0.6f;

        [Header("Light attack")]
        [SerializeField, Min(0)] private int lightAttackDamage = 10;
        [SerializeField, Min(0f)] private float lightAttackRange = 2f;
        [SerializeField, Range(1f, 360f)] private float lightAttackArcDegrees = 120f;
        [SerializeField, Min(0f)] private float lightAttackCooldownSeconds = 0.4f;

        [Header("Heavy attack")]
        [SerializeField, Min(0)] private int heavyAttackDamage = 25;
        [SerializeField, Min(0f)] private float heavyAttackRange = 2.5f;
        [SerializeField, Range(1f, 360f)] private float heavyAttackArcDegrees = 90f;
        [SerializeField, Min(0f)] private float heavyAttackWindupSeconds = 0.35f;
        [SerializeField, Min(0f)] private float heavyAttackCooldownSeconds = 1f;

        [Header("Soft lock-on")]
        [SerializeField] private bool softLockOnEnabled = true;
        [SerializeField, Min(0f)] private float softLockOnRange = 4f;
        [SerializeField, Range(1f, 360f)] private float softLockOnConeDegrees = 90f;

        [Header("Dodge")]
        [SerializeField, Min(0f)] private float dodgeDistance = 3f;
        [SerializeField, Min(0f)] private float dodgeDurationSeconds = 0.25f;
        [SerializeField, Min(0f)] private float dodgeInvulnerabilitySeconds = 0.3f;
        [SerializeField, Min(0f)] private float dodgeCooldownSeconds = 0.8f;

        public int TickRate => tickRate;

        public void ApplyTo(SimulationConfig config)
        {
            config.TickRate = tickRate;
            config.PlayerMoveSpeed = playerMoveSpeed;
            config.PlayerMaxHealth = playerMaxHealth;
            config.PlayerMaxMana = playerMaxMana;
            config.AwakeLimitMinutes = awakeLimitMinutes;
            config.FatigueDamagePercent = fatigueDamagePercent;
            config.FatigueDodgeRecoveryPercent = fatigueDodgeRecoveryPercent;
            config.GoodGearPercent = goodGearPercent;
            config.WornGearDamagePercent = wornGearDamagePercent;
            config.NoGearDamagePercent = noGearDamagePercent;
            config.NoGearHealingPercent = noGearHealingPercent;
            config.OutOfGateRefillSeconds = outOfGateRefillSeconds;
            config.ReviveHealthPercent = reviveHealthPercent;
            config.ChargeMoveSpeedPercent = chargeMoveSpeedPercent;
            config.ChargeTapGraceSeconds = chargeTapGraceSeconds;
            config.SprintSpeedPercent = sprintSpeedPercent;
            config.JumpHeight = jumpHeight;
            config.JumpSeconds = jumpSeconds;
            config.LightAttack = new AttackDefinition
            {
                Damage = lightAttackDamage, Range = lightAttackRange, ArcDegrees = lightAttackArcDegrees, CooldownSeconds = lightAttackCooldownSeconds,
            };
            config.HeavyAttack = new AttackDefinition
            {
                Damage = heavyAttackDamage, Range = heavyAttackRange, ArcDegrees = heavyAttackArcDegrees,
                WindupSeconds = heavyAttackWindupSeconds, CooldownSeconds = heavyAttackCooldownSeconds,
            };
            config.SoftLockOn = new SoftLockOnDefinition { Enabled = softLockOnEnabled, Range = softLockOnRange, ConeDegrees = softLockOnConeDegrees };
            config.Dodge = new DodgeDefinition
            {
                Distance = dodgeDistance, DurationSeconds = dodgeDurationSeconds,
                InvulnerabilitySeconds = dodgeInvulnerabilitySeconds, CooldownSeconds = dodgeCooldownSeconds,
            };
        }
    }
}
