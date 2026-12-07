using System.Collections.Generic;
using System.Linq;
using FishNet.Managing;
using FishNet.Transporting.Tugboat;
using HunterSystem.Game;
using HunterSystem.Online;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Builds the two greybox scenes from shared parts and keeps the game's content list current:
    /// <list type="bullet">
    /// <item>Assets/Scenes/Greybox.unity: the first fight. A player, three Goblins, the System HUD,
    /// skill visuals and the F5-F8 modifier toggles.</item>
    /// <item>Assets/Scenes/Arena.unity: the test arena. A player and the arena panel (F1) to spawn
    /// enemies and set level, loadout and modifiers.</item>
    /// </list>
    /// Data assets are created once and then left alone, so Inspector tuning survives a rebuild.
    /// GameContent lists the player tuning, progression, and every skill, modifier and enemy asset in
    /// the project; both scenes use it.
    /// Regenerate from the menu or with:
    /// Unity -batchmode -quit -projectPath . -executeMethod HunterSystem.Editor.GreyboxSceneBuilder.BuildAll
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Greybox.unity";
        public const string ArenaScenePath = "Assets/Scenes/Arena.unity";
        public const string CoopScenePath = "Assets/Scenes/Coop.unity";
        private const string MaterialsFolder = "Assets/Art/Materials";
        private const string DataFolder = "Assets/Data";
        private const string ProgressionPath = "Assets/Data/Progression.asset";
        private const string PlayerTuningPath = "Assets/Data/PlayerTuning.asset";
        private const string HubPath = "Assets/Data/Hub.asset";
        private const string PartyScalingPath = "Assets/Data/PartyScaling.asset";
        private const string ContentPath = "Assets/Data/GameContent.asset";
        private static readonly Color GoblinColour = new Color(0.8f, 0.2f, 0.2f);

        /// <summary>Demo modifiers, as created on a fresh project.</summary>
        private static readonly ModifierDefinition[] DemoModifierData =
        {
            new ModifierDefinition
            {
                Id = "searing", Name = "Searing", Description = "Fire skills deal 50% more damage.",
                AppliesToTag = SkillTags.Fire, DamagePercent = 50,
            },
            new ModifierDefinition
            {
                Id = "split-shot", Name = "Split Shot", Description = "Projectile skills fire three bolts in a fan.",
                AppliesToTag = SkillTags.Projectile, ExtraProjectiles = 2, ProjectileSpreadDegrees = 20f,
            },
            new ModifierDefinition
            {
                Id = "ember-core", Name = "Ember Core", Description = "Every fire hit bursts, burning nearby enemies for half the damage.",
                AppliesToTag = SkillTags.Fire, ExplosionRadius = 2.5f, ExplosionDamagePercent = 50,
            },
            new ModifierDefinition
            {
                Id = "deep-rend", Name = "Deep Rend", Description = "Rending Slash: 50% more damage, 25% shorter cooldown, 1 m longer reach.",
                AppliesToSkillId = "rending-slash", DamagePercent = 50, CooldownPercent = -25, RangeAdd = 1f,
            },
        };

        /// <summary>
        /// The four classes (ticket 24), in the order the picker shows them. Each level gives two
        /// points in the class's main stats on top of the free ones. Only the Rogue jumps high
        /// enough to clear an enemy: 450% of the 0.9 m base is 4.05 m, over the Warlord's 3.5 m.
        /// </summary>
        private static readonly ClassDefinition[] ClassData =
        {
            new ClassDefinition
            {
                Id = "warrior", Name = "Warrior", StatsPerLevel = ClassStats(str: 5, vit: 5),
                Description = "Front line. Heavy blades and the health to stand in the fight. +5 Strength, +5 Vitality each level.",
            },
            new ClassDefinition
            {
                Id = "rogue", Name = "Rogue", StatsPerLevel = ClassStats(agi: 5, luck: 5), JumpHeightPercent = 450,
                Description = "Quick knives up close, and a leap that clears an enemy's charge. +5 Agility, +5 Luck each level.",
            },
            new ClassDefinition
            {
                Id = "archer", Name = "Archer", StatsPerLevel = ClassStats(agi: 5, sense: 5),
                Description = "Keeps its distance: arrows, javelins and volleys. +5 Agility, +5 Sense each level.",
            },
            new ClassDefinition
            {
                Id = "wizard", Name = "Wizard", StatsPerLevel = ClassStats(intel: 5, sense: 5),
                Description = "Starts with one weak Fireball and grows into the strongest spells in the game. +5 Intelligence, +5 Sense each level.",
            },
            new ClassDefinition
            {
                // Ticket 55. Fights unarmed: quick palms and kicks up close, and a wave of force for reach.
                Id = "monk", Name = "Monk", StatsPerLevel = ClassStats(agi: 5, vit: 5), StartingWeaponId = "hand-wraps",
                Description = "Fights with bare hands: fast strikes, kicks, and a wave of force. +5 Agility, +5 Vitality each level.",
            },
            new ClassDefinition
            {
                // Ticket 56. Holy smites (Intelligence) and healing bolts that fly to an ally (Sense).
                Id = "cleric", Name = "Cleric", StatsPerLevel = ClassStats(intel: 5, sense: 5), StartingWeaponId = "acolyte-sceptre",
                Description = "A holy caster who keeps the party standing: smites that burn, and bolts of light that heal the ally they reach. +5 Intelligence, +5 Sense each level.",
            },
            new ClassDefinition
            {
                // Ticket 58. Dark spells that drain life: every hit heals the Warlock for part of it.
                Id = "warlock", Name = "Warlock", StatsPerLevel = ClassStats(intel: 5, luck: 5), StartingWeaponId = "hexed-rod",
                Description = "A dark caster who lives on what it takes: its spells heal it for part of the damage they deal. +5 Intelligence, +5 Luck each level.",
            },
            new ClassDefinition
            {
                // Ticket 57. Calls creatures that fight for it: their hits rise with Intelligence, their health with Sense.
                Id = "summoner", Name = "Summoner", StatsPerLevel = ClassStats(intel: 5, sense: 5), StartingWeaponId = "binding-staff",
                Description = "Calls creatures to fight for it, up to three at once, each for a while or until it falls. +5 Intelligence, +5 Sense each level.",
            },
        };

        private static int[] ClassStats(int str = 0, int agi = 0, int vit = 0, int intel = 0, int sense = 0, int luck = 0)
        {
            var stats = new int[PlayerStats.Count];
            stats[(int)Stat.Strength] = str;
            stats[(int)Stat.Agility] = agi;
            stats[(int)Stat.Vitality] = vit;
            stats[(int)Stat.Intelligence] = intel;
            stats[(int)Stat.Sense] = sense;
            stats[(int)Stat.Luck] = luck;
            return stats;
        }

        /// <summary>
        /// Every skill as created on a fresh project, in bar order (starters first, then by unlock level).
        /// After that the assets are the source of truth: rebuilding never overwrites them, except
        /// once to move a skill made before classes onto its class (see <see cref="GetOrCreateSkill"/>).
        /// </summary>
        private static readonly SkillDefinition[] SkillData =
        {
            // Warrior
            new SkillDefinition
            {
                Id = "rending-slash", Name = "Rending Slash", ClassId = "warrior", Effect = SkillEffectKind.Cone, Damage = 30, Range = 3f, ArcDegrees = 160f,
                CooldownSeconds = 4f, ScalingStat = Stat.Strength, Tags = new[] { "melee", "physical" },
                ChargeSeconds = 0.8f, ChargedDamagePercent = 100, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "ground-slam", Name = "Ground Slam", ClassId = "warrior", Effect = SkillEffectKind.Area, Damage = 20, Radius = 3.5f,
                CooldownSeconds = 6f, ScalingStat = Stat.Strength, Tags = new[] { "melee", "area", "physical" },
                ChargeSeconds = 1f, ChargedSizePercent = 100, ChargeUnlockLevel = 1,
            },
            // Rogue
            new SkillDefinition
            {
                Id = "twin-fangs", Name = "Twin Fangs", ClassId = "rogue", Effect = SkillEffectKind.Cone, Damage = 22, Range = 2.2f, ArcDegrees = 90f,
                CooldownSeconds = 2.5f, ScalingStat = Stat.Agility, Tags = new[] { "melee", "physical" },
                ChargeSeconds = 0.6f, ChargedDamagePercent = 80, ChargeUnlockLevel = 1,
            },
            // Archer
            new SkillDefinition
            {
                Id = "quick-shot", Name = "Quick Shot", ClassId = "archer", Effect = SkillEffectKind.Projectile, Damage = 16, Range = 14f, Radius = 0.4f,
                ProjectileSpeed = 24f, CooldownSeconds = 1.5f, ScalingStat = Stat.Agility, Tags = new[] { "projectile", "physical" },
            },
            new SkillDefinition
            {
                // Before classes this was a level-5 Strength skill for everyone; it is the Archer's heavy shot now.
                Id = "hunters-javelin", Name = "Hunter's Javelin", ClassId = "archer", Effect = SkillEffectKind.Projectile, Damage = 30, Range = 16f, Radius = 0.6f,
                ProjectileSpeed = 22f, CooldownSeconds = 5f, ScalingStat = Stat.Agility,
                Tags = new[] { "projectile", "physical" },
                ChargeSeconds = 1f, ChargedDamagePercent = 100, ChargeUnlockLevel = 1,
            },
            // Wizard
            new SkillDefinition
            {
                // The wizard's only starter, and weak: magic grows with the wizard (it was Fire Bolt before classes).
                Id = "fire-bolt", Name = "Fireball", ClassId = "wizard", Effect = SkillEffectKind.Projectile, Damage = 18, Range = 12f, Radius = 0.5f,
                ProjectileSpeed = 15f, CooldownSeconds = 2f, ScalingStat = Stat.Intelligence,
                Tags = new[] { "fire", "projectile", "magic" },
            },
            // Unlocks, by level
            new SkillDefinition
            {
                Id = "shadow-flurry", Name = "Shadow Flurry", ClassId = "rogue", Effect = SkillEffectKind.Area, Damage = 28, Radius = 2.5f,
                CooldownSeconds = 7f, ScalingStat = Stat.Agility, Tags = new[] { "melee", "area", "physical" },
            },
            new SkillDefinition
            {
                Id = "arrow-rain", Name = "Arrow Rain", ClassId = "archer", Effect = SkillEffectKind.Area, Damage = 26, Radius = 4f,
                CooldownSeconds = 8f, ScalingStat = Stat.Agility, Tags = new[] { "area", "physical" },
                ChargeSeconds = 1f, ChargedSizePercent = 60, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "flame-burst", Name = "Flame Burst", ClassId = "wizard", Effect = SkillEffectKind.Area, Damage = 35, Radius = 4f,
                CooldownSeconds = 8f, ScalingStat = Stat.Intelligence, Tags = new[] { "fire", "area", "magic" },
                ChargeSeconds = 1f, ChargedSizePercent = 60, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "shield-bash", Name = "Shield Bash", ClassId = "warrior", Effect = SkillEffectKind.Cone, Damage = 35, Range = 2f, ArcDegrees = 90f,
                CooldownSeconds = 6f, ScalingStat = Stat.Strength, Tags = new[] { "melee", "physical" },
            },
            new SkillDefinition
            {
                Id = "throwing-knives", Name = "Throwing Knives", ClassId = "rogue", Effect = SkillEffectKind.Projectile, Damage = 25, Range = 10f, Radius = 0.4f,
                ProjectileSpeed = 20f, CooldownSeconds = 4f, ScalingStat = Stat.Agility, Tags = new[] { "projectile", "physical" },
            },
            new SkillDefinition
            {
                Id = "arcane-orb", Name = "Arcane Orb", ClassId = "wizard", Effect = SkillEffectKind.Projectile, Damage = 45, Range = 12f, Radius = 1.2f,
                ProjectileSpeed = 9f, CooldownSeconds = 6f, ScalingStat = Stat.Intelligence, Tags = new[] { "projectile", "magic", "lightning" }, // ticket 97
                ChargeSeconds = 1f, ChargedDamagePercent = 80, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "whirlwind", Name = "Whirlwind", ClassId = "warrior", Effect = SkillEffectKind.Area, Damage = 30, Radius = 3.2f,
                CooldownSeconds = 7f, ScalingStat = Stat.Strength, Tags = new[] { "melee", "area", "physical" },
                ChargeSeconds = 1.2f, ChargedSizePercent = 80, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "eviscerate", Name = "Eviscerate", ClassId = "rogue", Effect = SkillEffectKind.Cone, Damage = 60, Range = 2.5f, ArcDegrees = 60f,
                CooldownSeconds = 9f, ScalingStat = Stat.Agility, Tags = new[] { "melee", "physical" },
                ChargeSeconds = 0.8f, ChargedDamagePercent = 100, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "volley", Name = "Volley", ClassId = "archer", Effect = SkillEffectKind.Cone, Damage = 40, Range = 10f, ArcDegrees = 40f,
                CooldownSeconds = 9f, ScalingStat = Stat.Agility, Tags = new[] { "projectile", "physical" },
                ChargeSeconds = 1f, ChargedSizePercent = 60, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "inferno-wave", Name = "Inferno Wave", ClassId = "wizard", Effect = SkillEffectKind.Cone, Damage = 45, Range = 6f, ArcDegrees = 70f,
                CooldownSeconds = 10f, ScalingStat = Stat.Intelligence, Tags = new[] { "fire", "magic" },
                ChargeSeconds = 1f, ChargedSizePercent = 60, ChargeUnlockLevel = 5,
            },
            new SkillDefinition
            {
                // The capstone: no charge, it is already enormous.
                Id = "monarchs-decree", Name = "Monarch's Decree", ClassId = "wizard", Effect = SkillEffectKind.Area, Damage = 80, Radius = 6f,
                CooldownSeconds = 20f, ScalingStat = Stat.Intelligence, Tags = new[] { "magic", "area", "lightning" }, // ticket 97
            },

            // Monk (ticket 55): two starters, then a skill at 3, 5, 10 and 15.
            new SkillDefinition
            {
                Id = "palm-strike", Name = "Palm Strike", ClassId = "monk", Effect = SkillEffectKind.Cone, Damage = 24, Range = 2.5f, ArcDegrees = 100f,
                CooldownSeconds = 3f, ScalingStat = Stat.Agility, Tags = new[] { "melee", "physical" },
            },
            new SkillDefinition
            {
                Id = "rising-kick", Name = "Rising Kick", ClassId = "monk", Effect = SkillEffectKind.Cone, Damage = 32, Range = 3f, ArcDegrees = 70f,
                CooldownSeconds = 5f, ScalingStat = Stat.Agility, Tags = new[] { "melee", "physical" },
            },
            new SkillDefinition
            {
                Id = "flurry-of-fists", Name = "Flurry of Fists", ClassId = "monk", Effect = SkillEffectKind.Area, Damage = 26, Radius = 2.5f,
                CooldownSeconds = 6f, ScalingStat = Stat.Agility, Tags = new[] { "melee", "physical", "area" },
            },
            new SkillDefinition
            {
                // Reach for a fighter with none: a wave of force, not magic.
                Id = "force-wave", Name = "Force Wave", ClassId = "monk", Effect = SkillEffectKind.Projectile, Damage = 28, Range = 10f, Radius = 0.7f, ProjectileSpeed = 16f,
                CooldownSeconds = 6f, ScalingStat = Stat.Agility, Tags = new[] { "projectile", "physical" },
            },
            new SkillDefinition
            {
                Id = "hundred-palms", Name = "Hundred Palms", ClassId = "monk", Effect = SkillEffectKind.Cone, Damage = 55, Range = 3f, ArcDegrees = 120f,
                CooldownSeconds = 9f, ScalingStat = Stat.Agility, Tags = new[] { "melee", "physical" },
                ChargeSeconds = 1f, ChargedDamagePercent = 80, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "dragons-descent", Name = "Dragon's Descent", ClassId = "monk", Effect = SkillEffectKind.Area, Damage = 60, Radius = 4f,
                CooldownSeconds = 12f, ScalingStat = Stat.Agility, Tags = new[] { "melee", "physical", "area" },
            },

            // Cleric (ticket 56): smites scale with Intelligence, heals with Sense. Mending Light flies to an ally; Sanctuary heals everyone near, the Cleric too.
            new SkillDefinition
            {
                Id = "smite", Name = "Smite", ClassId = "cleric", Effect = SkillEffectKind.Projectile, Damage = 20, Range = 12f, Radius = 0.5f, ProjectileSpeed = 16f,
                CooldownSeconds = 2.5f, ScalingStat = Stat.Intelligence, Tags = new[] { "magic", "projectile" , "holy" },
            },
            new SkillDefinition
            {
                Id = "mending-light", Name = "Mending Light", ClassId = "cleric", Effect = SkillEffectKind.Projectile, Damage = 0, Healing = 30, Range = 14f, Radius = 0.8f, ProjectileSpeed = 18f,
                CooldownSeconds = 6f, ScalingStat = Stat.Sense, Tags = new[] { "magic", "projectile" , "holy" },
            },
            new SkillDefinition
            {
                Id = "holy-nova", Name = "Holy Nova", ClassId = "cleric", Effect = SkillEffectKind.Area, Damage = 30, Radius = 3.5f,
                CooldownSeconds = 7f, ScalingStat = Stat.Intelligence, Tags = new[] { "magic", "area" , "holy" },
            },
            new SkillDefinition
            {
                Id = "sanctuary", Name = "Sanctuary", ClassId = "cleric", Effect = SkillEffectKind.Area, Damage = 0, Healing = 28, Radius = 5f,
                CooldownSeconds = 14f, ScalingStat = Stat.Sense, Tags = new[] { "magic", "area" , "holy" },
            },
            new SkillDefinition
            {
                Id = "judgement", Name = "Judgement", ClassId = "cleric", Effect = SkillEffectKind.Cone, Damage = 50, Range = 6f, ArcDegrees = 50f,
                CooldownSeconds = 9f, ScalingStat = Stat.Intelligence, Tags = new[] { "magic" , "holy" },
                ChargeSeconds = 1f, ChargedDamagePercent = 80, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "radiant-lance", Name = "Radiant Lance", ClassId = "cleric", Effect = SkillEffectKind.Projectile, Damage = 55, Range = 16f, Radius = 0.6f, ProjectileSpeed = 20f, Pierces = true,
                CooldownSeconds = 10f, ScalingStat = Stat.Intelligence, Tags = new[] { "magic", "projectile" , "holy" },
            },

            // Warlock (ticket 58): every spell drains life, healing the Warlock for part of what it deals.
            new SkillDefinition
            {
                Id = "shadow-bolt", Name = "Shadow Bolt", ClassId = "warlock", Effect = SkillEffectKind.Projectile, Damage = 20, Range = 12f, Radius = 0.5f, ProjectileSpeed = 16f,
                CooldownSeconds = 2.5f, ScalingStat = Stat.Intelligence, LifeStealPercent = 20, Tags = new[] { "magic", "projectile" },
            },
            new SkillDefinition
            {
                Id = "drain-touch", Name = "Drain Touch", ClassId = "warlock", Effect = SkillEffectKind.Cone, Damage = 22, Range = 2.5f, ArcDegrees = 90f,
                CooldownSeconds = 4f, ScalingStat = Stat.Intelligence, LifeStealPercent = 50, Tags = new[] { "magic" },
            },
            new SkillDefinition
            {
                Id = "hex-nova", Name = "Hex Nova", ClassId = "warlock", Effect = SkillEffectKind.Area, Damage = 28, Radius = 3f,
                CooldownSeconds = 7f, ScalingStat = Stat.Intelligence, LifeStealPercent = 25, Tags = new[] { "magic", "area" },
            },
            new SkillDefinition
            {
                Id = "soul-siphon", Name = "Soul Siphon", ClassId = "warlock", Effect = SkillEffectKind.Projectile, Damage = 32, Range = 12f, Radius = 0.6f, ProjectileSpeed = 15f,
                CooldownSeconds = 6f, ScalingStat = Stat.Intelligence, LifeStealPercent = 40, Tags = new[] { "magic", "projectile", "lightning" }, // ticket 97
            },
            new SkillDefinition
            {
                Id = "abyssal-wave", Name = "Abyssal Wave", ClassId = "warlock", Effect = SkillEffectKind.Cone, Damage = 48, Range = 6f, ArcDegrees = 70f,
                CooldownSeconds = 10f, ScalingStat = Stat.Intelligence, LifeStealPercent = 15, Tags = new[] { "magic" },
                ChargeSeconds = 1f, ChargedSizePercent = 60, ChargeUnlockLevel = 1,
            },
            new SkillDefinition
            {
                Id = "void-rupture", Name = "Void Rupture", ClassId = "warlock", Effect = SkillEffectKind.Area, Damage = 65, Radius = 5f,
                CooldownSeconds = 14f, ScalingStat = Stat.Intelligence, LifeStealPercent = 20, Tags = new[] { "magic", "area", "lightning" }, // ticket 97
            },

            // Summoner (ticket 57): summons hit with Intelligence and stand up with Sense; a summoner keeps at most three.
            new SkillDefinition
            {
                Id = "call-imp", Name = "Call Imp", ClassId = "summoner", Effect = SkillEffectKind.Summon, Damage = 9, SummonHealth = 60, SummonLifetimeSeconds = 20f,
                SummonAttackRange = 1.5f, SummonAttackSeconds = 0.9f, SummonMoveSpeed = 4.5f, SummonCount = 1,
                CooldownSeconds = 8f, ScalingStat = Stat.Intelligence, Tags = new[] { "summon" },
            },
            new SkillDefinition
            {
                Id = "spirit-lash", Name = "Spirit Lash", ClassId = "summoner", Effect = SkillEffectKind.Projectile, Damage = 16, Range = 11f, Radius = 0.5f, ProjectileSpeed = 16f,
                CooldownSeconds = 2.5f, ScalingStat = Stat.Intelligence, Tags = new[] { "summon", "projectile" },
            },
            new SkillDefinition
            {
                Id = "call-wolves", Name = "Call Wolves", ClassId = "summoner", Effect = SkillEffectKind.Summon, Damage = 7, SummonHealth = 45, SummonLifetimeSeconds = 15f,
                SummonAttackRange = 1.5f, SummonAttackSeconds = 0.8f, SummonMoveSpeed = 6f, SummonCount = 2,
                CooldownSeconds = 12f, ScalingStat = Stat.Intelligence, Tags = new[] { "summon" },
            },
            new SkillDefinition
            {
                Id = "soul-burst", Name = "Soul Burst", ClassId = "summoner", Effect = SkillEffectKind.Area, Damage = 28, Radius = 3.5f,
                CooldownSeconds = 7f, ScalingStat = Stat.Intelligence, Tags = new[] { "summon", "area" },
            },
            new SkillDefinition
            {
                Id = "call-golem", Name = "Call Golem", ClassId = "summoner", Effect = SkillEffectKind.Summon, Damage = 22, SummonHealth = 250, SummonLifetimeSeconds = 25f,
                SummonAttackRange = 2f, SummonAttackSeconds = 1.6f, SummonMoveSpeed = 3f, SummonCount = 1,
                CooldownSeconds = 22f, ScalingStat = Stat.Intelligence, Tags = new[] { "summon" },
            },
            new SkillDefinition
            {
                Id = "call-wraith", Name = "Call Wraith", ClassId = "summoner", Effect = SkillEffectKind.Summon, Damage = 26, SummonHealth = 110, SummonLifetimeSeconds = 20f,
                SummonAttackRange = 6f, SummonAttackSeconds = 1.2f, SummonMoveSpeed = 5f, SummonCount = 1,
                CooldownSeconds = 16f, ScalingStat = Stat.Intelligence, Tags = new[] { "summon" },
            },

            // The Warrior's Vanguard specialty (ticket 26, D-rank tier): learned only by Vanguards, from the start of D-rank.
            new SkillDefinition
            {
                // A heavy two-handed blow straight ahead: the Vanguard leads the charge into the first enemy.
                Id = "overhead-smash", Name = "Overhead Smash", ClassId = "warrior", SpecialtyId = "vanguard", Effect = SkillEffectKind.Cone, Damage = 55, Range = 3f, ArcDegrees = 90f,
                CooldownSeconds = 6f, ScalingStat = Stat.Strength, Tags = new[] { "melee", "physical" },
            },

            // The Warrior's Berserker specialty (ticket 26, B-rank tier, under the Vanguard): learned only by Berserkers, from the start of B-rank.
            new SkillDefinition
            {
                // A huge, short-cooldown swing: the Berserker stands in the crowd and keeps swinging.
                Id = "cleave", Name = "Cleave", ClassId = "warrior", SpecialtyId = "berserker", Effect = SkillEffectKind.Cone, Damage = 65, Range = 3.5f, ArcDegrees = 220f,
                CooldownSeconds = 4f, ScalingStat = Stat.Strength, Tags = new[] { "melee", "physical", "area" },
            },
            new SkillDefinition
            {
                // Hold to wind up a quake that empties the room around the Berserker.
                Id = "earthsplitter", Name = "Earthsplitter", ClassId = "warrior", SpecialtyId = "berserker", Effect = SkillEffectKind.Area, Damage = 80, Radius = 4.5f,
                CooldownSeconds = 11f, ScalingStat = Stat.Strength, Tags = new[] { "melee", "physical", "area" },
                ChargeSeconds = 1.2f, ChargedSizePercent = 60, ChargedDamagePercent = 80,
            },
        };

        /// <summary>
        /// The specialties' passives (ticket 26), as created on a fresh project. Always in effect for a hunter
        /// with the specialty; listed with the content's modifiers like any other.
        /// </summary>
        private static readonly ModifierDefinition[] SpecialtyModifierData =
        {
            new ModifierDefinition
            {
                Id = "vanguard-edge", Name = "Vanguard's Edge", Description = "Vanguard: physical skills deal 10% more damage.",
                AppliesToTag = SkillTags.Physical, DamagePercent = 10,
            },
            new ModifierDefinition
            {
                Id = "vanguard-advance", Name = "Advance", Description = "Vanguard: Shield Bash's cooldown is 30% shorter and it reaches 1 m further.",
                AppliesToSkillId = "shield-bash", CooldownPercent = -30, RangeAdd = 1f,
            },
            new ModifierDefinition
            {
                Id = "berserker-fury", Name = "Berserker's Fury", Description = "Berserker: melee skills deal 20% more damage.",
                AppliesToTag = SkillTags.Melee, DamagePercent = 20,
            },
            new ModifierDefinition
            {
                Id = "berserker-relentless", Name = "Relentless", Description = "Berserker: Whirlwind's cooldown is 35% shorter and it reaches 1 m further.",
                AppliesToSkillId = "whirlwind", CooldownPercent = -35, RadiusAdd = 1f,
            },
        };

        /// <summary>
        /// Skills made before classes whose asset file keeps its old name, and those whose name,
        /// unlock level, scaling stat or damage changed when they moved onto a class.
        /// </summary>
        private static readonly Dictionary<string, string> SkillFileNames = new Dictionary<string, string> { ["fire-bolt"] = "Fire Bolt" };
        private static readonly HashSet<string> RetunedForClasses = new HashSet<string> { "fire-bolt", "hunters-javelin" };

        /// <summary>Three Goblins at 25 XP each: enough for the first level-up (50 XP) in one fight.</summary>
        private static readonly Vector3[] GoblinSpawns = { new Vector3(0f, 0f, 8f), new Vector3(-4f, 0f, 10f), new Vector3(4f, 0f, 10f) };

        /// <summary>
        /// The first crafting materials (ticket 127): five overworld ones in two tiers, ore by rank, and one special material per race.
        /// Tier is the lowest rank of the band: E for E and D, C for C and B, A for A and S.
        /// </summary>
        private static readonly (string id, string name, string tier, int value, string text)[] MaterialData =
        {
            ("wood-e", "Wood", "E", 5, "Plain timber from the wild."), ("wood-c", "Heartwood", "C", 20, "Dense timber from old trees."),
            ("stone-e", "Stone", "E", 5, "Rough quarried stone."), ("stone-c", "Granite", "C", 20, "Hard, fine-grained stone."),
            ("herb-e", "Herb", "E", 5, "A common healing plant."), ("herb-c", "Moonherb", "C", 20, "A rare herb that blooms at night."),
            ("hide-e", "Hide", "E", 5, "A raw animal skin."), ("hide-c", "Tough Hide", "C", 20, "Thick hide from a strong beast."),
            ("fibre-e", "Fibre", "E", 5, "Plant fibre for cord and cloth."), ("fibre-c", "Silk Fibre", "C", 20, "Fine, strong thread."),
            ("iron", "Iron Ore", "E", 10, "Ore from the first dungeons."), ("steel", "Steel Ore", "C", 40, "Ore from deeper dungeons."),
            ("starmetal", "Starmetal", "A", 150, "Metal that fell from the sky."),
            ("goblin-trinket", "Goblin Trinket", "E", 15, "A shiny scrap a goblin treasured."), ("wolf-pelt", "Wolf Pelt", "E", 15, "A thick pelt from a dire wolf."),
            ("boar-tusk", "Boar Tusk", "E", 15, "A curved tusk from an armoured boar."), ("bone-dust", "Bone Dust", "C", 40, "Ground from the old dead."),
            ("rotten-ichor", "Rotten Ichor", "C", 40, "Foul fluid from the risen."), ("fish-scale", "Fish Scale", "C", 40, "A wide scale from a deep creature."),
            ("mermaid-pearl", "Mermaid Pearl", "C", 90, "A pearl from the drowned places."), ("dragon-scale", "Dragon Scale", "A", 200, "A scale from dragon kin."),
        };

        /// <summary>
        /// Ticket 129: each race drops its special material (goblins their trinkets, beasts wolf pelts), and rooms that every gate uses
        /// carry ore veins (the entrance hall, which is safe, and each fighting room), so every gate has two or more. Set once, while a
        /// piece has none or a race names none; after that the Inspector's values stand.
        /// </summary>
        private static void GiveRacesTheirMaterialsAndRoomsTheirVeins(RaceAsset[] races)
        {
            foreach (var race in races)
            {
                if (!string.IsNullOrEmpty(race.SpecialMaterialId)) continue;
                race.SetSpecialMaterial(race.Id == "goblins" ? "goblin-trinket" : race.Id == "beasts" ? "wolf-pelt" : race.Id == "skeletons" ? "bone-dust" : race.Id == "fish-creatures" ? "fish-scale" : race.Id == "mermaids" ? "mermaid-pearl" : race.Id == "zombies" ? "rotten-ichor" : race.Id == "dragon-kin" ? "dragon-scale" : "");
                EditorUtility.SetDirty(race);
            }
            var veinRooms = new Dictionary<string, Vector3> { ["EntranceHall"] = new Vector3(-3.5f, 0f, 3f), ["GoblinDen"] = new Vector3(5f, 0f, -6f),
                ["GuardRoom"] = new Vector3(-6f, 0f, -7f), ["ProvingGround"] = new Vector3(-6f, 0f, -8f), ["RaidBarracks"] = new Vector3(-8f, 0f, -8f),
                ["WarrenDen"] = new Vector3(5f, 0f, -6f), ["WarrenGuardRoom"] = new Vector3(-6f, 0f, -7f), ["HollowDen"] = new Vector3(5f, 0f, -6f) }; // ticket 79: the rebuilt rooms keep their veins
            foreach (var guid in AssetDatabase.FindAssets("t:RoomPieceAsset"))
            {
                var piece = AssetDatabase.LoadAssetAtPath<RoomPieceAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece != null && piece.name == "GreatHall" && piece.Veins.Count > 0) { piece.SetVeins(null); EditorUtility.SetDirty(piece); continue; } // the Warren would have four
                if (piece == null || piece.Veins.Count > 0 || !veinRooms.TryGetValue(piece.name, out var at)) continue;
                piece.SetVeins(new[] { at });
                EditorUtility.SetDirty(piece);
            }
        }

        /// <summary>Creates any missing content assets and refreshes the content list, without touching the scenes.</summary>
        [MenuItem("Hunter System/Refresh Content")]
        public static void RefreshContent() => GetOrCreateContent();

        [MenuItem("Hunter System/Rebuild All Scenes")]
        public static void BuildAll()
        {
            Build();
            BuildArena();
            BuildCoop();
        }

        [MenuItem("Hunter System/Rebuild Greybox Scene")]
        public static void Build() => BuildScene(ScenePath, simulation =>
        {
            simulation.AddComponent<DebugModifierToggles>();
            var goblin = GetOrCreateGoblinDefinition();
            var goblinMaterial = GetOrCreateMaterial("Greybox_Goblin", GoblinColour);
            for (var i = 0; i < GoblinSpawns.Length; i++)
                GreyboxVisuals.CreateEnemy($"Goblin {i + 1}", GoblinSpawns[i], goblin, goblinMaterial);
        });

        [MenuItem("Hunter System/Rebuild Test Arena Scene")]
        public static void BuildArena() => BuildScene(ArenaScenePath, simulation =>
            Wire(simulation.AddComponent<ArenaPanel>(), ("enemyMaterial", GetOrCreateMaterial("Greybox_Goblin", GoblinColour))));

        /// <summary>
        /// The co-op spike scene: no player placed (players appear as they join), the online views,
        /// the launcher menu, and two inactive network managers: Tugboat for local play, FishyFacepunch for Steam.
        /// </summary>
        [MenuItem("Hunter System/Rebuild Co-op Scene")]
        public static void BuildCoop() => BuildScene(CoopScenePath, simulation =>
        {
            var runner = simulation.GetComponent<SimulationRunner>();
            var runnerSettings = new SerializedObject(runner);
            runnerSettings.FindProperty("useHub").boolValue = true; // the co-op scene gathers in the hub
            runnerSettings.ApplyModifiedPropertiesWithoutUndo();
            Wire(simulation.AddComponent<HubView>(),
                ("floorMaterial", GetOrCreateMaterial("Greybox_HubFloor", new Color(0.5f, 0.47f, 0.42f))),
                ("wallMaterial", GetOrCreateMaterial("Greybox_GateWall", new Color(0.3f, 0.3f, 0.34f))),
                ("boardMaterial", GetOrCreateMaterial("Greybox_GateBoard", new Color(0.25f, 0.4f, 0.75f))),
                ("shopMaterial", GetOrCreateMaterial("Greybox_Shop", new Color(0.75f, 0.6f, 0.25f))));
            simulation.AddComponent<GateBoard>();
            simulation.AddComponent<TextScenePlayer>();
            Wire(simulation.AddComponent<GateView>(),
                ("floorMaterial", GetOrCreateMaterial("Greybox_GateFloor", new Color(0.42f, 0.44f, 0.5f))),
                ("wallMaterial", GetOrCreateMaterial("Greybox_GateWall", new Color(0.3f, 0.3f, 0.34f))),
                ("checkpointMaterial", GetOrCreateMaterial("Greybox_Checkpoint", new Color(0.35f, 0.35f, 0.4f))),
                ("checkpointActiveMaterial", GetOrCreateMaterial("Greybox_CheckpointActive", new Color(0.3f, 0.9f, 1f))),
                ("portalMaterial", GetOrCreateMaterial("Greybox_Portal", new Color(0.55f, 0.95f, 1f))));
            simulation.AddComponent<GateHud>();
            AddCoopParts(simulation);
        }, includePlayer: false);

        /// <summary>
        /// What a scene needs to be played together (the co-op scene, and the open world: tickets 13 and 45): player and
        /// enemy views made as people join, the shop, boss telegraphs and raid marks, and the host-or-join menu with both
        /// networks (local UDP and Steam). Players are made by the views, so such a scene has no "Player 1" of its own.
        /// </summary>
        private static void AddCoopParts(GameObject simulation)
        {
            Wire(simulation.AddComponent<OnlineViews>(),
                ("localPlayerMaterial", GetOrCreateMaterial("Greybox_Player", new Color(0.2f, 0.45f, 0.85f))),
                ("remotePlayerMaterial", GetOrCreateMaterial("Greybox_Ally", new Color(0.25f, 0.75f, 0.4f))),
                ("swingMaterial", GetOrCreateMaterial("Greybox_Swing", new Color(1f, 0.85f, 0.3f))),
                ("enemyMaterial", GetOrCreateMaterial("Greybox_Goblin", GoblinColour)),
                ("bossMaterial", GetOrCreateMaterial("Greybox_Boss", new Color(0.55f, 0.12f, 0.12f))));
            simulation.AddComponent<ShopPanel>();
            simulation.AddComponent<StoragePanel>(); // the guild chest (ticket 144)
            simulation.AddComponent<ScribePanel>(); // the guild scribe (ticket 132)
            simulation.AddComponent<CookingPanel>(); // the guild kitchen (ticket 134)
            simulation.AddComponent<CraftingPanel>(); // the guild smith (ticket 130)
            Wire(simulation.AddComponent<BossTelegraphView>(),
                ("areaMaterial", GetOrCreateMaterial("Greybox_TelegraphArea", new Color(0.55f, 0.18f, 0.12f))),
                ("fillMaterial", GetOrCreateMaterial("Greybox_TelegraphFill", new Color(1f, 0.3f, 0.12f))),
                ("edgeMaterial", GetOrCreateMaterial("Greybox_TelegraphEdge", new Color(1f, 0.85f, 0.25f))));
            Wire(simulation.AddComponent<RaidView>(), ("markMaterial", GetOrCreateMaterial("Greybox_RaidMark", Color.white)));
            var local = CreateNetwork<Tugboat>("Network (Local UDP)");
            var steam = CreateNetwork<FishyFacepunch.FishyFacepunch>("Network (Steam)");
            Wire(simulation.AddComponent<CoopLauncher>(), ("localNetwork", local), ("steamNetwork", steam));
        }

        /// <summary>
        /// An inactive Fish-Net network manager with the given transport; the launcher activates the
        /// one it uses. Fish-Net sends on its own network tick (30 Hz by default), which would add up
        /// to a tick of delay each way on top of ours, so it runs at the simulation's 60 Hz.
        /// </summary>
        private static GameObject CreateNetwork<TTransport>(string name) where TTransport : Component
        {
            var network = new GameObject(name);
            network.SetActive(false);
            network.AddComponent<TTransport>();
            var time = network.AddComponent<FishNet.Managing.Timing.TimeManager>();
            var so = new SerializedObject(time);
            so.FindProperty("_tickRate").intValue = 60;
            so.ApplyModifiedPropertiesWithoutUndo();
            network.AddComponent<NetworkManager>();
            return network;
        }

        /// <summary>A scene with the shared parts (light, camera, floor, simulation, player), plus <paramref name="addExtras"/>.</summary>
        private static void BuildScene(string path, System.Action<GameObject> addExtras, bool includePlayer = true)
        {
            // New scene first: opening it unloads unused assets, which would orphan anything loaded before.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var content = GetOrCreateContent();
            var cameraRig = CreateLightCameraAndFloor();
            var simulation = CreateSimulation(content);
            if (includePlayer) CreatePlayer(cameraRig);
            addExtras(simulation);

            EditorSceneManager.SaveScene(scene, path);
            RegisterScenes();
        }

        // --- Shared scene parts ------------------------------------------------------------

        private static ThirdPersonCamera CreateLightCameraAndFloor()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            // Matches the rig's starting orbit so the scene view looks right before Play.
            var focus = Vector3.up * ThirdPersonCamera.DefaultTargetHeight;
            camera.transform.position = CameraMath.OrbitPosition(focus, 0f, ThirdPersonCamera.DefaultPitch, ThirdPersonCamera.DefaultDistance);
            camera.transform.rotation = Quaternion.LookRotation(focus - camera.transform.position, Vector3.up);

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(5f, 1f, 5f); // 50 m x 50 m
            floor.GetComponent<Renderer>().sharedMaterial = GetOrCreateMaterial("Greybox_Floor", new Color(0.55f, 0.55f, 0.55f));

            return camera.gameObject.AddComponent<ThirdPersonCamera>();
        }

        private static GameObject CreateSimulation(GameContentAsset content)
        {
            var simulation = new GameObject("Simulation");
            Wire(simulation.AddComponent<SimulationRunner>(), ("content", content));
            simulation.AddComponent<SystemHud>();
            simulation.AddComponent<ClassPicker>();
            Wire(simulation.AddComponent<PerfectDodgeView>(), ("ringMaterial", GetOrCreateMaterial("Greybox_PerfectDodge", new Color(0.55f, 0.95f, 1f))));
            Wire(simulation.AddComponent<SkillEffectsView>(),
                ("projectileMaterial", GetOrCreateMaterial("Greybox_Fire", new Color(1f, 0.45f, 0.1f))),
                ("areaMaterial", GetOrCreateMaterial("Greybox_SkillArea", new Color(1f, 0.75f, 0.3f))),
                ("coneMaterial", GetOrCreateMaterial("Greybox_SkillCone", new Color(0.6f, 0.85f, 1f))),
                ("explosionMaterial", GetOrCreateMaterial("Greybox_Explosion", new Color(1f, 0.3f, 0.05f))));
            return simulation;
        }

        /// <summary>The player sits at the feet; the capsule and the swing marker are children above.</summary>
        private static void CreatePlayer(ThirdPersonCamera cameraRig)
        {
            var player = new GameObject("Player 1");
            var playerView = player.AddComponent<PlayerView>();
            var playerBody = GreyboxVisuals.CreateVisual(player, PrimitiveType.Capsule, "Capsule", new Vector3(0f, 1f, 0f), Vector3.one,
                GetOrCreateMaterial("Greybox_Player", new Color(0.2f, 0.45f, 0.85f)));
            // A flat slab in front of the player, shown for a moment on each light attack.
            var swing = GreyboxVisuals.CreateVisual(player, PrimitiveType.Cube, "Swing Marker", new Vector3(0f, 1f, 1.1f), new Vector3(1.6f, 0.1f, 0.9f),
                GetOrCreateMaterial("Greybox_Swing", new Color(1f, 0.85f, 0.3f)));
            Wire(playerView, ("swingMarker", swing.gameObject), ("body", playerBody));
            Wire(cameraRig, ("target", player.transform));
        }

        /// <summary>Greybox first (the default build scene), then the arena, then anything else.</summary>
        private static void RegisterScenes()
        {
            var builtScenes = new[] { ScenePath, ArenaScenePath, CoopScenePath, OverworldPatchScenePath, ContinentScenePath, OpenWorldScenePath };
            var existing = builtScenes.Where(p => AssetDatabase.LoadAssetAtPath<SceneAsset>(p) != null).Select(p => new EditorBuildSettingsScene(p, true));
            var others = EditorBuildSettings.scenes.Where(s => !builtScenes.Contains(s.path));
            EditorBuildSettings.scenes = existing.Concat(others).ToArray();
            AssetDatabase.SaveAssets();
        }

        // --- Content -----------------------------------------------------------------------

        /// <summary>
        /// The GameContent asset, with every skill, modifier and enemy asset in the project listed.
        /// Existing order is kept (it sets the starting bar) and newly found assets are appended, so
        /// adding content is a matter of creating its asset.
        /// </summary>
        private static GameContentAsset GetOrCreateContent()
        {
            RoomEncounterSplit.Split(); // ticket 72: rooms made before encounters existed hand their enemies over first
            var tuning = GetOrCreateSingle<PlayerTuningAsset>(PlayerTuningPath);
            var progression = GetOrCreateSingle<ProgressionAsset>(ProgressionPath); // its defaults hold the default curve
            MigrateToLevelCap20(progression);
            EnsureLightningTags(); // ticket 97 // before any asset is made from the new data, so only old assets are retuned
            var classes = ClassData.Select(GetOrCreateClass).ToArray();
            var skills = SkillData.Concat(SpecialtyTreeSkills).Concat(FusedSkillData).Select(data => GetOrCreateSkill(data, classes)).ToArray();
            var modifiers = DemoModifierData.Select(GetOrCreateModifier).ToArray();
            var passives = SpecialtyModifierData.Concat(SpecialtyTreePassives).Select(GetOrCreateModifier).ToArray();
            var races = new[] { GetOrCreateGoblinRace(), GetOrCreateBeastRace(), GetOrCreateSkeletonRace(), GetOrCreateFishRace(), GetOrCreateMermaidRace(), GetOrCreateZombieRace(), GetOrCreateDragonKinRace() }; // tickets 63 and 95
            var enemies = new[] { GetOrCreateGoblinDefinition(), GetOrCreateHobgoblinDefinition(), GetOrCreateGoblinArcher(), GetOrCreateDireWolf(), GetOrCreateArmouredBoar(), GetOrCreateGoblinShaman(), GetOrCreateRaidCrystal(), GetOrCreateSkeletonArcher(), GetOrCreateSkeletonSwordsman(), GetOrCreateFishLunger(), GetOrCreateFishSpitter(), GetOrCreateMermaidSinger(), GetOrCreateMermaidSpearThrower(), GetOrCreateMermaidSiren(), GetOrCreateShambler(), GetOrCreateBloater(), GetOrCreateZombieSpitter(), GetOrCreateDragonWarden(), GetOrCreateWyvern(), GetOrCreateDrake() };

            // Each class's two trials (ADR 0022), with a clear reward that suits the class.
            var trialRewards = new Dictionary<string, string> { ["warrior"] = "deep-rend", ["rogue"] = "split-shot", ["archer"] = "split-shot", ["wizard"] = "searing", ["monk"] = "split-shot", ["cleric"] = "split-shot", ["warlock"] = "split-shot", ["summoner"] = "split-shot" };
            var trials = classes.Where(c => trialRewards.ContainsKey(c.Id)).ToDictionary(c => c.Id, c =>
            {
                var reward = modifiers.Where(m => m.Id == trialRewards[c.Id]).ToArray();
                return new[] { GetOrCreateTrial(c.DisplayName, "D", reward), GetOrCreateTrial(c.DisplayName, "B", reward) };
            });
            var gates = new[] { GetOrCreateGoblinWarren(modifiers), GetOrCreateThornwoodHollow(), GetOrCreateGoblinKingRaid(modifiers), GetOrCreateCellarWarren() }.Concat(trials.Values.SelectMany(t => t))
                .Concat(GetOrCreateHiddenGates()).ToArray(); // ticket 171: more hidden gates out in the land
            ReworkTheRaidAsTheBattlefield(gates); // ticket 111
            ReworkGatesWithTheNewPieces(gates); // ticket 79
            GiveWarriorItsSpecialties(classes.First(c => c.Id == "warrior"), trials["warrior"], passives);
            foreach (var c in classes)
                if (trials.TryGetValue(c.Id, out var own)) FillSpecialtyTree(c, own, passives);
            var bosses = new[] { GetOrCreateGoblinWarlord(), GetOrCreateGoblinKing() };
            var hub = GetOrCreateSingle<HubAsset>(HubPath);
            var battlefield = gates.First(g => g.Id == "battlefield");
            var scenes = new[] { GetOrCreateArrivalScene(), GetOrCreateBattlefieldQuestScene(battlefield), GetOrCreateWatchtowerScene(battlefield) }.Concat(GetOrCreatePromotionScenes()).Concat(GetOrCreateFriendScenes())
                .Concat(classes.Where(c => trials.ContainsKey(c.Id)).SelectMany(c => trials[c.Id].Select(t => GetOrCreateTrialScene(t, c.DisplayName)))).ToArray();
            var scaling = GetOrCreateSingle<PartyScalingAsset>(PartyScalingPath); // its defaults are the starting tiers

            var content = AssetDatabase.LoadAssetAtPath<GameContentAsset>(ContentPath);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<GameContentAsset>();
                AssetDatabase.CreateAsset(content, ContentPath);
            }

            // More gear (ticket 61): four sets and two weapons per class, each new piece in its gates' drop lists.
            content.SetGear(GetOrCreateMoreGear(content.Gear, gates.First(g => g.Id == "thornwood-hollow"), gates.First(g => g.IsRaid), trials));

            GiveRacesTheirMaterialsAndRoomsTheirVeins(races); // ticket 129
            content.SetRaces(WithEveryProjectAsset(content.Races, races));
            content.SetFriendLines(GetOrCreateFriendLines()); // ticket 52
            content.FillPetDefaults(); // ticket 157: pets that can be tamed
            Vector3 Dock(double lat, double lon) { var p = ContinentSetup.GeoToWorld(lat, lon); return new Vector3(p.x, 0f, p.y); } // ticket 125: docks on flat coast, found on the heights map
            content.SetFerries(WithEveryProjectAsset(content.Ferries, new[]
            {
                GetOrCreate<FerryAsset>("Ferries", "Egadi Ferry", a => a.Set("egadi-ferry", "Ferry to the Egadi islands", "Trapani", Dock(38.0160, 12.5048), "Favignana", Dock(37.9296, 12.3297), null)),
                GetOrCreate<FerryAsset>("Ferries", "Aeolian Ferry", a => a.Set("aeolian-ferry", "Ferry to the Aeolian islands", "Milazzo", Dock(38.2273, 15.2373), "Lipari", Dock(38.4656, 14.9533), "riftlands")),
            }));
            var warrenGate = gates.First(g => g.Id == "goblin-warren");
            var hollowGate = gates.First(g => g.Id == "thornwood-hollow");
            content.SetSideQuests(WithEveryProjectAsset(content.SideQuests, new[] // ticket 161: the first side quest
            {
                GetOrCreate<SideQuestAsset>("SideQuests", "Leak at the Village", a => a.Set("leak-at-the-village", "[side quest name: write me]", "E", "[villager: write me]", hollowGate, warrenGate, hollowGate, 150, townPoints: 6)),
            }));
            foreach (var firstQuest in content.SideQuests.Where(q => q != null && q.Id == "leak-at-the-village"))
                if (firstQuest.FillTownPointsIfUnset(6)) EditorUtility.SetDirty(firstQuest);
            foreach (var promotion in scenes.Where(sc => sc.Id == "promotion-d")) // ticket 162: a later scene that knows the village was helped
                if (promotion.AddLineIfMissing(new TextSceneAsset.Line { speaker = "[Guild NPC]", text = $"[the guild has heard what became of the village by the leak: {TextSceneAsset.Unwritten}]", ifQuestDone = "leak-at-the-village" })) EditorUtility.SetDirty(promotion);
            var thornwood = gates.First(g => g.Id == "thornwood-hollow");
            if (string.IsNullOrEmpty(thornwood.RewardPetId)) { thornwood.SetRewardPet("tasmanian-devil"); EditorUtility.SetDirty(thornwood); } // a reward-only pet; the developer may move it
            var manaPotion = GetOrCreate<PotionAsset>("Potions", "Mana Potion", a => a.Set("mana-potion", "Mana Potion", 25, 50));
            var foodAssets = new[]
            {
                GetOrCreate<FoodAsset>("Food", "Plain Rations", a => a.Set("plain-rations", "Plain Rations", 1, 10)),
                GetOrCreate<FoodAsset>("Food", "Hearty Meal", a => a.Set("hearty-meal", "Hearty Meal", 2, 25)),
                GetOrCreate<FoodAsset>("Food", "Travel Rations", a => a.Set("travel-rations", "Travel Rations", 1, 6)),
            };
            var kitAssets = new[]
            {
                GetOrCreate<CampingGearAsset>("CampingGear", "Worn Camping Kit", a => a.Set("worn-kit", "Worn Camping Kit", 20, 1, 60)),
                GetOrCreate<CampingGearAsset>("CampingGear", "Standard Camping Kit", a => a.Set("standard-kit", "Standard Camping Kit", 10, 2, 200)),
                GetOrCreate<CampingGearAsset>("CampingGear", "Fine Camping Kit", a => a.Set("fine-kit", "Fine Camping Kit", 5, 4, 600)),
            };
            content.SetOutfitting(WithEveryProjectAsset(content.Foods, foodAssets), WithEveryProjectAsset(content.CampingGear, kitAssets));
            foreach (var shop in content.Shops)
                if (shop != null && shop.Id == "guild-exchange" && shop.FoodStock.Count == 0) { shop.SetOutfitting(foodAssets, kitAssets, true); EditorUtility.SetDirty(shop); } // ticket 119: it feeds, kits and mends
            content.SetPotions(WithEveryProjectAsset(content.Potions, new[] { manaPotion }));
            foreach (var shop in content.Shops)
                if (shop != null && shop.Id == "guild-exchange" && shop.Stock.Count == 0) { shop.SetStock(new[] { manaPotion }); EditorUtility.SetDirty(shop); } // ticket 142
            content.SetStorages(WithEveryProjectAsset(content.Storages, new[] { GetOrCreateGuildChest(hub) }));
            content.SetScrolls(WithEveryProjectAsset(content.Scrolls, skills.Where(skill => !IsFusedSkill(skill.Id)).Select(skill =>
            {
                // One scroll per class and specialty skill (ticket 113): a specialty's skills lock to that specialty, the rest to their class.
                var lockedClass = skill.Class != null ? new[] { skill.Class } : new ClassDefinitionAsset[0];
                var lockedSpecialty = skill.Specialty != null ? new[] { skill.Specialty } : new string[0];
                return GetOrCreate<ScrollDefinitionAsset>("Scrolls", "Scroll of " + skill.DisplayName, a => a.Set("scroll-" + skill.Id, "Scroll of " + skill.DisplayName,
                    "Read it to learn " + skill.DisplayName + ".", skill, skill.Specialty != null ? new ClassDefinitionAsset[0] : lockedClass, lockedSpecialty, 50));
            })));
            MakeIngredients(races); // ticket 133
            MakeWildIngredients(); // ticket 171: what hunted animals drop
            content.SetMaterials(WithEveryProjectAsset(content.Materials, MaterialData.Select(m =>
                GetOrCreate<MaterialDefinitionAsset>("Materials", m.name, a => a.Set(m.id, m.name, m.tier, m.value, m.text)))));
            content.SetWildlife(WithEveryProjectAsset(content.Animals, MakeAnimals(content)), MakeTownsfolk()); // ticket 171
            MakeBusinesses(); // ticket 172: every business's own stock, in the shops list below with every other store
            content.ReplaceContent(tuning, progression,
                WithEveryProjectAsset(content.Classes, classes),
                WithEveryProjectAsset(content.Skills, skills),
                WithEveryProjectAsset(content.Modifiers, modifiers.Concat(passives)),
                WithEveryProjectAsset(content.Enemies, enemies),
                WithEveryProjectAsset(content.Gates, gates),
                WithEveryProjectAsset(content.Bosses, bosses),
                hub,
                WithEveryProjectAsset(content.Scenes, scenes),
                scaling,
                WithEveryProjectAsset(content.Shops, new[] { GetOrCreateGuildStore(hub) }));
            MakeShapedRooms(); // ticket 75
            MakeThemeKits(content); // ticket 77
            MakeLightingMoods(content); // ticket 80
            MakeCrafting(content, hub); // ticket 130
            MakeCooking(content, hub); // ticket 134
            StockTheMarket(content); // ticket 133: the materials are in the list by now
            MakeFusions(content, hub, skills); // ticket 132: after the materials and scrolls exist
            GiveGatesTheirScrolls(content);
            GiveQuestsTheirRewardTables(content);
            ItemIconSetup.SetUp(content); // ticket 152: a placeholder icon for every item without a hand-made one
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
            // Saving re-imports the asset; hand back the reloaded object, or scene references to it come out empty.
            return AssetDatabase.LoadAssetAtPath<GameContentAsset>(ContentPath);
        }

        private static readonly string[] RankOrder = { "E", "D", "C", "B", "A", "S" };

        /// <summary>
        /// Ticket 114: each skill has a rank, from its old unlock level (the old bands: E 1 to 15, D 16 to 35, and so on). A specialty's
        /// skill takes the rank of the level it was remapped to (D at 5, B at 13). A gate's scroll list is the scrolls of its rank, or of the
        /// nearest lower rank that has any (no skill sits at C, A or S). A scroll any class can read is Rare, so it comes up less. Set once:
        /// a gate that already has a list keeps it.
        /// </summary>
        private static void GiveGatesTheirScrolls(GameContentAsset content)
        {
            var rankOf = new Dictionary<string, int>();
            foreach (var scroll in content.Scrolls)
            {
                if (scroll == null || scroll.Skill == null || IsFusedSkill(scroll.Skill.Id)) continue; // a fused scroll never drops
                if (!scroll.IsLocked && scroll.Rarity == Rarity.Common) { scroll.SetRarity(Rarity.Rare); EditorUtility.SetDirty(scroll); }
                var level = OldUnlockLevelOf(scroll.Skill);
                rankOf[scroll.Id] = scroll.Skill.Specialty != null ? (level >= 13 ? 3 : level >= 5 ? 1 : 0) : (level <= 15 ? 0 : 1);
            }
            foreach (var gate in content.Gates)
            {
                if (gate == null || gate.ScrollPool.Count > 0) continue;
                var rank = System.Math.Max(0, System.Array.IndexOf(RankOrder, gate.Rank)); // a gate with no rank is an E gate
                for (var r = rank; r >= 0; r--)
                {
                    var here = content.Scrolls.Where(s => s != null && rankOf.TryGetValue(s.Id, out var skillRank) && skillRank == r).ToArray();
                    if (here.Length == 0) continue;
                    gate.SetScrollPool(here);
                    EditorUtility.SetDirty(gate);
                    break;
                }
            }
        }

        /// <summary>
        /// Ticket 115: every rank-up quest gate and every class trial gets a quest reward table with all the classes and no scrolls, a
        /// blank for the developer to fill ("developer picks"). Done once: a gate with a table keeps it.
        /// </summary>
        private static void GiveQuestsTheirRewardTables(GameContentAsset content)
        {
            var trialIds = new HashSet<string>(content.Classes.Where(c => c != null).SelectMany(c => c.TrialGates).Where(g => g != null).Select(g => g.Id));
            foreach (var gate in content.Gates)
            {
                if (gate == null || !(gate.CarriesRankUpQuest || trialIds.Contains(gate.Id))) continue;
                gate.SetEmptyQuestTable(content.Classes.Where(c => c != null));
                EditorUtility.SetDirty(gate);
            }
        }

        /// <summary>The unlock level a skill asset was saved with (the field no longer exists in code, but old assets still hold it).</summary>
        private static int OldUnlockLevelOf(SkillDefinitionAsset asset)
        {
            var text = System.IO.File.ReadAllText(AssetDatabase.GetAssetPath(asset));
            var match = System.Text.RegularExpressions.Regex.Match(text, @"unlockLevel:\s*(\d+)");
            return match.Success ? int.Parse(match.Groups[1].Value) : 1;
        }

        /// <summary>
        /// The current list, then the given defaults, then every other asset of the type found anywhere
        /// in the project, without repeats. (The content test still fails on assets added after the last rebuild.)
        /// </summary>
        private static T[] WithEveryProjectAsset<T>(IReadOnlyList<T> current, IEnumerable<T> defaults) where T : Object
        {
            var everyAsset = AssetDatabase.FindAssets($"t:{typeof(T).Name}")
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)));
            return current.Where(a => a != null).Concat(defaults).Concat(everyAsset).Distinct().ToArray();
        }

        /// <summary>Assigns private [SerializeField] references, as dragging them in the Inspector would.</summary>
        private static void Wire(Object target, params (string field, Object value)[] fields)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in fields) so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// The guild's store, in the hub beside the gate board (ticket 22). It is the easiest store
        /// to reach and pays the least: half an item's value. Stores in the towns pay more.
        /// </summary>
        /// <summary>The storage chest in the guild town, across from the store (ticket 144).</summary>
        private static StorageAsset GetOrCreateGuildChest(HubAsset hub)
        {
            var centre = hub.ToDefinition().Centre;
            return GetOrCreate<StorageAsset>("Storage", "Guild Chest", a => a.Set("guild-chest", "Guild Chest", new Vector3(centre.X + 7f, 0f, centre.Z + 5f), 2.5f));
        }

        private static ShopAsset GetOrCreateGuildStore(HubAsset hub)
        {
            var centre = hub.ToDefinition().Centre;
            return GetOrCreate<ShopAsset>("Shops", "Guild Exchange", a =>
                a.Set("guild-exchange", "Guild Exchange", new Vector3(centre.X - 7f, 0f, centre.Z + 5f), 2.5f, 50));
        }

        /// <summary>
        /// Ticket 112: a project still at the old cap of 95 is brought down to 20, once: the curve, bands and free points, each
        /// class's per-level bonuses times five, and the unlock levels that the old scale put above 20 (specialty tiers, charges)
        /// moved to where their old band starts. It runs only while the progression asset is not yet at the game's cap, so it never repeats.
        /// </summary>
        private static void MigrateToLevelCap20(ProgressionAsset progression)
        {
            if (progression.LevelCap == ProgressionDefinition.GameLevelCap) return;
            progression.SetToGameLevelCap();
            EditorUtility.SetDirty(progression);
            foreach (var guid in AssetDatabase.FindAssets("t:ClassDefinitionAsset"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<ClassDefinitionAsset>(AssetDatabase.GUIDToAssetPath(guid));
                asset.MultiplyStatsPerLevel(5); // 94 levels / 19 levels, about 5
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
        }

        private static ClassDefinitionAsset GetOrCreateClass(ClassDefinition data)
        {
            var asset = GetOrCreate<ClassDefinitionAsset>("Classes", data.Name, a => a.CopyFrom(data));
            // A new class's weapon (ticket 55): the gear asset with that id, set once if the class has none.
            if (asset.StartingWeapon == null && data.StartingWeaponId != null)
            {
                var weapon = AssetDatabase.FindAssets("t:GearDefinitionAsset").Select(g => AssetDatabase.LoadAssetAtPath<GearDefinitionAsset>(AssetDatabase.GUIDToAssetPath(g)))
                    .FirstOrDefault(g => g != null && g.Id == data.StartingWeaponId);
                if (weapon != null)
                {
                    asset.SetStartingWeapon(weapon);
                    EditorUtility.SetDirty(asset);
                }
            }
            return asset;
        }

        /// <summary>
        /// The skill's asset, created if missing. A skill asset made before classes (no class yet)
        /// is moved onto its class once, and retuned if it changed when it did; after that, as with
        /// every asset, the Inspector's values stand.
        /// </summary>
        private static SkillDefinitionAsset GetOrCreateSkill(SkillDefinition data, ClassDefinitionAsset[] classes)
        {
            var characterClass = classes.FirstOrDefault(c => c.Id == data.ClassId);
            var fileName = SkillFileNames.TryGetValue(data.Id, out var old) ? old : data.Name;
            var asset = GetOrCreate<SkillDefinitionAsset>("Skills", fileName, a =>
            {
                a.CopyFrom(data);
                a.SetClass(characterClass);
            });
            if (asset.ManaCost == 0 && asset.CooldownSeconds > 0f) // ticket 118: a cost from the cooldown, once; the Inspector's value stands after that
            {
                asset.SetManaCost(Mathf.Max(1, Mathf.RoundToInt(asset.CooldownSeconds * 5f)));
                EditorUtility.SetDirty(asset);
            }
            if (asset.Class == null && characterClass != null && asset.Id == data.Id)
            {
                asset.SetClass(characterClass);
                if (RetunedForClasses.Contains(data.Id)) asset.SetForClasses(data.Name, data.ScalingStat, data.Damage);
                EditorUtility.SetDirty(asset);
            }
            return asset;
        }

        private static ModifierDefinitionAsset GetOrCreateModifier(ModifierDefinition data) =>
            GetOrCreate<ModifierDefinitionAsset>("Modifiers", data.Name, a => a.CopyFrom(data));

        private static EnemyDefinitionAsset GetOrCreateGoblinDefinition() =>
            GetOrCreate<EnemyDefinitionAsset>("Enemies", "Goblin", a =>
            {
                a.SetStats("Goblin", maxHealth: 30, moveSpeed: 3f, stopDistance: 1.2f);
                a.SetRace(GetOrCreateGoblinRace());
            });

        // --- Enemy races (ticket 63) -------------------------------------------------------------

        /// <summary>The first race: small green placeholders that take half as much again from holy light.</summary>
        private static RaceAsset GetOrCreateGoblinRace() =>
            LabelledAI(GetOrCreate<RaceAsset>("Races", "Goblins", a => a.Set("goblins", "Goblins", new Color(0.36f, 0.58f, 0.24f), new Vector3(1f, 0.9f, 1f),
                new[] { new RaceAsset.TagDamage { tag = SkillTags.Holy, percent = 150 } })));

        /// <summary>The Beasts: low, long, brown placeholders that take half as much again from fire. Their enemies come in tickets 65 and 66.</summary>
        private static RaceAsset GetOrCreateBeastRace() =>
            LabelledAI(GetOrCreate<RaceAsset>("Races", "Beasts", a => a.Set("beasts", "Beasts", new Color(0.55f, 0.38f, 0.22f), new Vector3(1.2f, 0.7f, 1.5f),
                new[] { new RaceAsset.TagDamage { tag = SkillTags.Fire, percent = 150 } })));

        /// <summary>
        /// Ticket 97: two Wizard spells (Arcane Orb, a bolt; Monarch's Decree, an area) and two Warlock skills (Soul Siphon, a bolt; Void Rupture, an area)
        /// carry the lightning tag. The builder data has it for a fresh project; this adds it to skill assets made before, once.
        /// </summary>
        private static void EnsureLightningTags()
        {
            var ids = new HashSet<string> { "arcane-orb", "monarchs-decree", "soul-siphon", "void-rupture" };
            foreach (var guid in AssetDatabase.FindAssets("t:SkillDefinitionAsset"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<SkillDefinitionAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null || !ids.Contains(asset.Id) || !asset.AddTag(SkillTags.Lightning)) continue;
                EditorUtility.SetDirty(asset);
            }
        }

        /// <summary>Ticket 97: the fish creatures, scaled and finned from bog and sea. Lightning does half as much again.</summary>
        private static RaceAsset GetOrCreateFishRace() =>
            LabelledAI(GetOrCreate<RaceAsset>("Races", "Fish Creatures", a => a.Set("fish-creatures", "Fish creatures", new Color(0.25f, 0.55f, 0.55f), new Vector3(1f, 0.95f, 1.2f),
                new[] { new RaceAsset.TagDamage { tag = SkillTags.Lightning, percent = 150 } })));

        /// <summary>Ticket 99: dragon kin: scaled, horned, part dragon. They resist fire (25 %); arrows find the gaps in their scales (150 %).</summary>
        private static RaceAsset GetOrCreateDragonKinRace() =>
            LabelledAI(GetOrCreate<RaceAsset>("Races", "Dragon Kin", a => a.Set("dragon-kin", "Dragon kin", new Color(0.65f, 0.25f, 0.2f), new Vector3(1.1f, 1.1f, 1.2f),
                new[] { new RaceAsset.TagDamage { tag = SkillTags.Fire, percent = 25 }, new RaceAsset.TagDamage { tag = SkillTags.Projectile, percent = 150 } })));

        /// <summary>Ticket 99: a shielded brute (the brute behaviour, ticket 66) with a telegraphed cone of fire breath from past its bite.</summary>
        private static EnemyDefinitionAsset GetOrCreateDragonWarden() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Dragon Warden", a =>
            {
                a.SetStats("Dragon Warden", maxHealth: 160, moveSpeed: 2f, stopDistance: 1.7f);
                a.SetAttackAndReward(damage: 26, range: 2.1f, windupSeconds: 1.2f, cooldownSeconds: 2.6f, xpReward: 90);
                a.SetGuard(arcDegrees: 140f, block: 75, breakDamage: 70, brokenSeconds: 4f, turnDegreesPerSecond: 90f);
                a.SetBreath(range: 7f, arcDegrees: 60f, damage: 22, windup: 1.3f, cooldown: 7f);
                a.SetHeight(2f);
                a.SetRace(GetOrCreateDragonKinRace());
            }));

        /// <summary>Ticket 99: a winged skirmisher (the skirmisher behaviour): it hovers and dives from above as its lunge.</summary>
        private static EnemyDefinitionAsset GetOrCreateWyvern() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Wyvern", a =>
            {
                a.SetStats("Wyvern", maxHealth: 48, moveSpeed: 4.4f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 14, range: 1.4f, windupSeconds: 0.55f, cooldownSeconds: 1.8f, xpReward: 55);
                a.SetSkirmisher(circle: 5.5f, lunge: 8f, speed: 14f, backOff: 3.5f, circleFor: 1.6f);
                a.SetDive(2.5f);
                a.SetHeight(1.6f);
                a.SetRace(GetOrCreateDragonKinRace());
            }));

        /// <summary>Ticket 99: a drake caster that strengthens the others (the shaman's strengthen, ticket 67; it does not heal).</summary>
        private static EnemyDefinitionAsset GetOrCreateDrake() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Drake", a =>
            {
                a.SetStats("Drake", maxHealth: 52, moveSpeed: 2.6f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 0, range: 0f, windupSeconds: 0.5f, cooldownSeconds: 1.5f, xpReward: 70);
                a.SetSupport(keep: 6f, range: 8f, castFor: 1.2f, cooldown: 4f, heal: 0, buffDamage: 35, buffSpeed: 20, buffFor: 7f);
                a.SetHeight(1.8f);
                a.SetRace(GetOrCreateDragonKinRace());
            }));

        /// <summary>Ticket 96: the zombies: rotting, slow and many, sickly green-grey. Fire does half as much again.</summary>
        private static RaceAsset GetOrCreateZombieRace() =>
            LabelledAI(GetOrCreate<RaceAsset>("Races", "Zombies", a => a.Set("zombies", "Zombies", new Color(0.45f, 0.55f, 0.42f), new Vector3(1f, 1f, 1f),
                new[] { new RaceAsset.TagDamage { tag = SkillTags.Fire, percent = 150 } })));

        /// <summary>Ticket 96: a slow shambler: cheap, weak, and met in crowds (encounters put many in a room).</summary>
        private static EnemyDefinitionAsset GetOrCreateShambler() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Shambler", a =>
            {
                a.SetStats("Shambler", maxHealth: 18, moveSpeed: 1.5f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 6, range: 1.6f, windupSeconds: 0.9f, cooldownSeconds: 2.4f, xpReward: 12);
                a.SetHeight(1.7f);
                a.SetRace(GetOrCreateZombieRace());
            }));

        /// <summary>Ticket 96: a bloater, a slow brute that bursts on death into a telegraphed sickness cloud (damage over time while standing in it).</summary>
        private static EnemyDefinitionAsset GetOrCreateBloater() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Bloater", a =>
            {
                a.SetStats("Bloater", maxHealth: 90, moveSpeed: 1.4f, stopDistance: 1.5f);
                a.SetAttackAndReward(damage: 16, range: 1.9f, windupSeconds: 1.1f, cooldownSeconds: 2.8f, xpReward: 50);
                a.SetBurst(radius: 3.5f, warn: 1.2f, cloud: 5f, perSecond: 8);
                a.SetHeight(1.9f);
                a.SetRace(GetOrCreateZombieRace());
            }));

        /// <summary>Ticket 96: a spitter (the archer behaviour): lobs sickness that leaves a short-lived puddle where it falls.</summary>
        private static EnemyDefinitionAsset GetOrCreateZombieSpitter() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Zombie Spitter", a =>
            {
                a.SetStats("Zombie Spitter", maxHealth: 26, moveSpeed: 2f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 8, range: 11f, windupSeconds: 1f, cooldownSeconds: 2.6f, xpReward: 36);
                a.SetRanged(preferred: 8f, retreat: 4f, speed: 11f, range: 13f);
                a.SetPuddle(seconds: 4f, radius: 1.6f, perSecond: 6);
                a.SetHeight(1.7f);
                a.SetRace(GetOrCreateZombieRace());
            }));

        /// <summary>Ticket 98: the mermaids, sea-folk singers and spear carriers. Lightning does half as much again.</summary>
        private static RaceAsset GetOrCreateMermaidRace() =>
            LabelledAI(GetOrCreate<RaceAsset>("Races", "Mermaids", a => a.Set("mermaids", "Mermaids", new Color(0.35f, 0.65f, 0.85f), new Vector3(0.95f, 1.05f, 0.95f),
                new[] { new RaceAsset.TagDamage { tag = SkillTags.Lightning, percent = 150 } })));

        /// <summary>Ticket 98: a singer who heals and strengthens (the shaman's support behaviour, ticket 67).</summary>
        private static EnemyDefinitionAsset GetOrCreateMermaidSinger() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Mermaid Singer", a =>
            {
                a.SetStats("Mermaid Singer", maxHealth: 34, moveSpeed: 2.6f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 0, range: 0f, windupSeconds: 0.5f, cooldownSeconds: 1.5f, xpReward: 48);
                a.SetSupport(keep: 6f, range: 8f, castFor: 1.2f, cooldown: 4f, heal: 30, buffDamage: 25, buffSpeed: 20, buffFor: 6f);
                a.SetHeight(1.7f);
                a.SetRace(GetOrCreateMermaidRace());
            }));

        /// <summary>Ticket 98: a spear thrower (the archer behaviour, ticket 64).</summary>
        private static EnemyDefinitionAsset GetOrCreateMermaidSpearThrower() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Mermaid Spear Thrower", a =>
            {
                a.SetStats("Mermaid Spear Thrower", maxHealth: 36, moveSpeed: 2.8f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 16, range: 11f, windupSeconds: 0.9f, cooldownSeconds: 2.4f, xpReward: 50);
                a.SetRanged(preferred: 8f, retreat: 4.5f, speed: 17f, range: 15f);
                a.SetHeight(1.7f);
                a.SetRace(GetOrCreateMermaidRace());
            }));

        /// <summary>Ticket 98: a siren (a new behaviour): her telegraphed song pulls hunters in a 70 degree cone toward her; a dodge or stepping out of the cone breaks it.</summary>
        private static EnemyDefinitionAsset GetOrCreateMermaidSiren() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Mermaid Siren", a =>
            {
                a.SetStats("Mermaid Siren", maxHealth: 42, moveSpeed: 2.6f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 0, range: 0f, windupSeconds: 1.1f, cooldownSeconds: 4.5f, xpReward: 60);
                a.SetSiren(range: 9f, arcDegrees: 70f, pullFor: 1.2f, speed: 4f, keep: 7f);
                a.SetHeight(1.7f);
                a.SetRace(GetOrCreateMermaidRace());
            }));

        /// <summary>Ticket 97: a lunging skirmisher (the skirmisher behaviour): lurches out of the water in a short, hard lunge.</summary>
        private static EnemyDefinitionAsset GetOrCreateFishLunger() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Fish Lunger", a =>
            {
                a.SetStats("Fish Lunger", maxHealth: 38, moveSpeed: 3.8f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 12, range: 1.2f, windupSeconds: 0.5f, cooldownSeconds: 1.7f, xpReward: 35);
                a.SetSkirmisher(circle: 4f, lunge: 6.5f, speed: 12f, backOff: 2.5f, circleFor: 1.3f);
                a.SetHeight(1.2f);
                a.SetRace(GetOrCreateFishRace());
            }));

        /// <summary>Ticket 97: a ranged spitter (the archer behaviour): keeps back and spits.</summary>
        private static EnemyDefinitionAsset GetOrCreateFishSpitter() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Fish Spitter", a =>
            {
                a.SetStats("Fish Spitter", maxHealth: 28, moveSpeed: 2.6f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 11, range: 10f, windupSeconds: 0.8f, cooldownSeconds: 2.2f, xpReward: 38);
                a.SetRanged(preferred: 7f, retreat: 4f, speed: 13f, range: 13f);
                a.SetHeight(1.2f);
                a.SetRace(GetOrCreateFishRace());
            }));

        /// <summary>Ticket 95: the Skeletons: bones and old armour, pale grey. Holy light hurts them half again as much; arrows pass through their bones.</summary>
        private static RaceAsset GetOrCreateSkeletonRace() =>
            LabelledAI(GetOrCreate<RaceAsset>("Races", "Skeletons", a => a.Set("skeletons", "Skeletons", new Color(0.78f, 0.78f, 0.74f), new Vector3(0.9f, 1.1f, 0.9f),
                new[] { new RaceAsset.TagDamage { tag = SkillTags.Holy, percent = 150 }, new RaceAsset.TagDamage { tag = SkillTags.Projectile, percent = 75 } })));

        /// <summary>Ticket 95: a skeleton archer (the archer behaviour, ticket 64): keeps its distance, a shorter draw and a harder bite than a goblin's.</summary>
        private static EnemyDefinitionAsset GetOrCreateSkeletonArcher() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Skeleton Archer", a =>
            {
                a.SetStats("Skeleton Archer", maxHealth: 32, moveSpeed: 2.6f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 14, range: 11f, windupSeconds: 0.9f, cooldownSeconds: 2.4f, xpReward: 45);
                a.SetRanged(preferred: 8f, retreat: 4.5f, speed: 15f, range: 15f);
                a.SetHeight(1.7f);
                a.SetRace(GetOrCreateSkeletonRace());
            }));

        /// <summary>Ticket 95: a quick sword skeleton (the skirmisher behaviour, ticket 65): darts in, cuts, and back out.</summary>
        private static EnemyDefinitionAsset GetOrCreateSkeletonSwordsman() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Skeleton Swordsman", a =>
            {
                a.SetStats("Skeleton Swordsman", maxHealth: 44, moveSpeed: 4.2f, stopDistance: 1.3f);
                a.SetAttackAndReward(damage: 13, range: 1.5f, windupSeconds: 0.5f, cooldownSeconds: 1.6f, xpReward: 40);
                a.SetSkirmisher(circle: 4.5f, lunge: 6f, speed: 11f, backOff: 3f, circleFor: 1.4f);
                a.SetHeight(1.7f);
                a.SetRace(GetOrCreateSkeletonRace());
            }));

        /// <summary>A placeholder look: labelled "AI" so the developer can find it to replace.</summary>
        private static T LabelledAI<T>(T asset) where T : Object
        {
            var labels = AssetDatabase.GetLabels(asset);
            if (!labels.Contains("AI")) AssetDatabase.SetLabels(asset, labels.Append("AI").ToArray());
            return asset;
        }

        /// <summary>A slower, tougher enemy with a longer, harder-hitting telegraph, so the arena has a real choice.</summary>
        private static EnemyDefinitionAsset GetOrCreateHobgoblinDefinition() =>
            GetOrCreate<EnemyDefinitionAsset>("Enemies", "Hobgoblin", a =>
            {
                a.SetStats("Hobgoblin", maxHealth: 90, moveSpeed: 2.2f, stopDistance: 1.4f);
                a.SetRace(GetOrCreateGoblinRace());
                a.SetAttackAndReward(damage: 20, range: 1.9f, windupSeconds: 0.8f, cooldownSeconds: 2.2f, xpReward: 60);
            });

        /// <summary>
        /// Ticket 64: the first enemy that fights from range. It stands off at 7 m, backs away from anyone within 4 m,
        /// and looses a slow, telegraphed shot that a sidestep, a dodge or a jump avoids.
        /// </summary>
        private static EnemyDefinitionAsset GetOrCreateGoblinArcher() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Goblin Archer", a =>
            {
                a.SetStats("Goblin Archer", maxHealth: 24, moveSpeed: 2.8f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 12, range: 10f, windupSeconds: 0.8f, cooldownSeconds: 2.2f, xpReward: 35);
                a.SetRanged(preferred: 7f, retreat: 4f, speed: 14f, range: 14f);
                a.SetRace(GetOrCreateGoblinRace());
            }));

        /// <summary>
        /// Ticket 65: the first Beast, a fast skirmisher. Dire, not an ordinary wolf (gate creatures read as monsters).
        /// It circles at 5 m, crouches, lunges 7 m and bites, then backs off 3 m and circles again; a pack spreads round its prey.
        /// </summary>
        private static EnemyDefinitionAsset GetOrCreateDireWolf() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Dire Wolf", a =>
            {
                a.SetStats("Dire Wolf", maxHealth: 40, moveSpeed: 4.5f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 10, range: 1.1f, windupSeconds: 0.45f, cooldownSeconds: 1.5f, xpReward: 30);
                a.SetSkirmisher(circle: 5f, lunge: 7f, speed: 12f, backOff: 3f, circleFor: 1.5f);
                a.SetHeight(1f);
                a.SetRace(GetOrCreateBeastRace());
            }));

        /// <summary>
        /// Ticket 66: the second Beast, a shielded brute. Its armoured front (140 degrees) stops 80% of a hit; 60 heavy damage
        /// into it breaks the guard for 4 s. It turns slowly (90 degrees a second) and gores, after a long windup, only what is still in front of it.
        /// </summary>
        private static EnemyDefinitionAsset GetOrCreateArmouredBoar() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Armoured Boar", a =>
            {
                a.SetStats("Armoured Boar", maxHealth: 140, moveSpeed: 2f, stopDistance: 1.6f);
                a.SetAttackAndReward(damage: 24, range: 2f, windupSeconds: 1.2f, cooldownSeconds: 2.5f, xpReward: 70);
                a.SetGuard(arcDegrees: 140f, block: 80, breakDamage: 60, brokenSeconds: 4f, turnDegreesPerSecond: 90f);
                a.SetHeight(1.4f);
                a.SetRace(GetOrCreateBeastRace());
            }));

        /// <summary>
        /// Ticket 67: a goblin that stays back (6 m from any hunter) and, every 4 s, casts for 1.2 s on an ally within 8 m:
        /// a heal of a quarter of its health, or if nobody is hurt, 30% more damage and 25% more speed for 6 s. Hit it mid-cast to stop it.
        /// </summary>
        private static EnemyDefinitionAsset GetOrCreateGoblinShaman() =>
            LabelledAI(GetOrCreate<EnemyDefinitionAsset>("Enemies", "Goblin Shaman", a =>
            {
                a.SetStats("Goblin Shaman", maxHealth: 30, moveSpeed: 2.6f, stopDistance: 1.2f);
                a.SetAttackAndReward(damage: 0, range: 0f, windupSeconds: 0.5f, cooldownSeconds: 1.5f, xpReward: 40);
                a.SetSupport(keep: 6f, range: 8f, castFor: 1.2f, cooldown: 4f, heal: 25, buffDamage: 30, buffSpeed: 25, buffFor: 6f);
                a.SetHeight(1.6f);
                a.SetRace(GetOrCreateGoblinRace());
            }));

        // --- The room kit and the first gate (ticket 17) -----------------------------------------

        private static EncounterAsset.Spawn At(EnemyDefinitionAsset enemy, float x, float z) =>
            new EncounterAsset.Spawn { enemy = enemy, offset = new Vector3(x, 0f, z) };

        private static RoomPieceAsset GetOrCreateRoom(string name, float width, float length, bool checkpoint) =>
            GetOrCreate<RoomPieceAsset>("Rooms", name, a => a.Set(width, length, checkpoint));

        /// <summary>Who waits in a room (ticket 72), named after the room it was first made for.</summary>
        private static EncounterAsset GetOrCreateEncounter(string name, params EncounterAsset.Spawn[] spawns) =>
            GetOrCreate<EncounterAsset>("Encounters", name, a => a.Set(spawns));

        private static EncounterAsset GetOrCreateBossEncounter(string name, BossDefinitionAsset boss, Vector3 at) =>
            GetOrCreate<EncounterAsset>("Encounters", name, a => a.Set(new EncounterAsset.Spawn[0], boss, at));

        /// <summary>One room of a gate: a piece, and who waits in it (none for an empty room).</summary>
        private static GateDefinitionAsset.RoomEntry Room(RoomPieceAsset piece, EncounterAsset encounter = null) => new GateDefinitionAsset.RoomEntry(piece, encounter);

        /// <summary>The Warlord's chamber and the Warlord waiting in it, shared by the warren and the class trials.</summary>
        private static GateDefinitionAsset.RoomEntry WarlordChamber() => Room(GetOrCreateRoom("Warlord Chamber", 22f, 26f, checkpoint: false),
            GetOrCreateBossEncounter("Warlord Chamber", GetOrCreateGoblinWarlord(), new Vector3(0f, 0f, 6f)));

        /// <summary>Three goblins: the warren's first fight, Thornwood Hollow's only one and the D trials'.</summary>
        private static EncounterAsset GoblinDenEncounter()
        {
            var goblin = GetOrCreateGoblinDefinition();
            return GetOrCreateEncounter("Goblin Den", At(goblin, -4f, 4f), At(goblin, 4f, 4f), At(goblin, 0f, 7f));
        }

        private static BossDefinitionAsset.Attack BossAttack(BossAttackKind kind, int damage, float windup, float cooldown,
            float range = 0f, float arc = 120f, float radius = 0f, float speed = 0f, float sweepSeconds = 0f, bool clockwise = true) => new BossDefinitionAsset.Attack
        {
            kind = kind, damage = damage, windupSeconds = windup, cooldownSeconds = cooldown, range = range, arcDegrees = arc, radius = radius, speed = speed,
            sweepSeconds = sweepSeconds, sweepClockwise = clockwise,
        };

        /// <summary>
        /// The first boss (ticket 18): a Goblin Warlord. A sweep in front whose hit travels round 180° in a second,
        /// always clockwise (ticket 60: get behind it, or out or dodge before it reaches you), a slam all
        /// around it (get out), and a charge at anyone out of reach (step aside), each with a long
        /// readable telegraph. At half health it enrages: quicker, and four goblins join.
        /// </summary>
        private static BossDefinitionAsset GetOrCreateGoblinWarlord()
        {
            var goblin = GetOrCreateGoblinDefinition();
            BossDefinitionAsset.Add At(float x, float z) => new BossDefinitionAsset.Add { enemy = goblin, offset = new Vector3(x, 0f, z) };
            return WithRace(GetOrCreate<BossDefinitionAsset>("Bosses", "Goblin Warlord", a => a.Set("Goblin Warlord", health: 600, speed: 2.4f, stop: 1.8f, xp: 300,
                new[]
                {
                    BossAttack(BossAttackKind.Sweep, damage: 22, windup: 0.9f, cooldown: 1.2f, range: 4.5f, arc: 180f, sweepSeconds: 1f, clockwise: true),
                    BossAttack(BossAttackKind.Slam, damage: 30, windup: 1.1f, cooldown: 1.6f, radius: 3.5f),
                    BossAttack(BossAttackKind.Charge, damage: 26, windup: 1.0f, cooldown: 1.8f, range: 12f, radius: 1.2f, speed: 11f),
                },
                new[] { At(-4f, 0f), At(4f, 0f), At(-2f, -3f), At(2f, -3f) })), GetOrCreateGoblinRace());
        }

        /// <summary>A boss made before ticket 63 gets its race; one already set (perhaps by hand) is kept.</summary>
        private static BossDefinitionAsset WithRace(BossDefinitionAsset boss, RaceAsset race)
        {
            if (boss.Race != null) return boss;
            boss.SetRace(race);
            EditorUtility.SetDirty(boss);
            return boss;
        }

        /// <summary>
        /// The first gate, built from eight kit pieces (the corridor is used three times): an empty
        /// entrance hall, three fights of rising size joined by corridors with a checkpoint in the
        /// first two, then an antechamber checkpoint and the Warlord's chamber. Greybox content for
        /// proving the gate runtime, not a designed dungeon.
        /// </summary>
        private static GateDefinitionAsset GetOrCreateGoblinWarren(ModifierDefinitionAsset[] rewardPool)
        {
            var goblin = GetOrCreateGoblinDefinition();
            var hobgoblin = GetOrCreateHobgoblinDefinition();
            var entrance = GetOrCreateRoom("Entrance Hall", 10f, 10f, checkpoint: false);
            var corridor = GetOrCreateRoom("Corridor", 4f, 8f, checkpoint: false);
            var den = Room(GetOrCreateRoom("Goblin Den", 14f, 18f, checkpoint: true), GoblinDenEncounter());
            var guardRoom = Room(GetOrCreateRoom("Guard Room", 16f, 20f, checkpoint: true), GetOrCreateEncounter("Guard Room",
                At(goblin, -5f, 3f), At(goblin, 5f, 3f), At(goblin, -3f, 7f), At(goblin, 3f, 7f), At(hobgoblin, 0f, 8f)));
            var hall = Room(GetOrCreateRoom("Great Hall", 18f, 22f, checkpoint: false), GetOrCreateEncounter("Great Hall",
                At(goblin, -6f, 2f), At(goblin, 6f, 2f), At(goblin, -3f, 6f), At(goblin, 3f, 6f), At(hobgoblin, -4f, 9f), At(hobgoblin, 4f, 9f)));
            var antechamber = Room(GetOrCreateRoom("Antechamber", 8f, 8f, checkpoint: true)); // a checkpoint just before the boss
            return GetOrCreate<GateDefinitionAsset>("Gates", "Goblin Warren",
                a => a.Set("goblin-warren", "Goblin Warren", new[] { Room(entrance), Room(corridor), den, Room(corridor), guardRoom, Room(corridor), hall, antechamber, WarlordChamber() },
                    rewardPool));
        }

        /// <summary>
        /// A two-floor test gate (ticket 117): a goblin den, stairs down in its last room, then a floor of an antechamber and the Warlord. It has no
        /// place on the map: the board offers it as it offers any gate without a site.
        /// </summary>
        private static GateDefinitionAsset GetOrCreateCellarWarren()
        {
            var entrance = GetOrCreateRoom("Entrance Hall", 10f, 10f, checkpoint: false);
            var corridor = GetOrCreateRoom("Corridor", 4f, 8f, checkpoint: false);
            var den = Room(GetOrCreateRoom("Goblin Den", 14f, 18f, checkpoint: true), GoblinDenEncounter());
            var antechamber = Room(GetOrCreateRoom("Antechamber", 8f, 8f, checkpoint: true));
            var upper = new[] { Room(entrance), Room(corridor), den };
            return GetOrCreate<GateDefinitionAsset>("Gates", "Cellar Warren", a =>
            {
                a.Set("cellar-warren", "Cellar Warren", upper);
                a.SetLowerFloors(2, new Vector3(0f, 0f, 7f), new[]
                {
                    new GateDefinitionAsset.FloorEntry { rooms = new[] { Room(entrance), Room(corridor), antechamber, WarlordChamber() }, stairsRoom = -1 },
                });
            });
        }

        // --- The first raid (ticket 29) -------------------------------------------------------------

        /// <summary>A raid's crystal: it only stands there and takes hits. Broken together, they drop the boss's shield.</summary>
        private static EnemyDefinitionAsset GetOrCreateRaidCrystal() =>
            GetOrCreate<EnemyDefinitionAsset>("Enemies", "Shield Crystal", a =>
            {
                a.SetStats("Shield Crystal", maxHealth: 150, moveSpeed: 0f, stopDistance: 0f);
                a.SetAttackAndReward(damage: 0, range: 0f, windupSeconds: 0.5f, cooldownSeconds: 1f, xpReward: 0);
            });

        /// <summary>
        /// The first raid boss (ticket 29): the Goblin King. The Warlord's three answers (sweep, slam, charge), bigger and
        /// tougher, with six goblins at its enrage. Its raid phases (shield crystals, then the shelter blasts) are the
        /// gate's, not the boss's.
        /// </summary>
        private static BossDefinitionAsset GetOrCreateGoblinKing()
        {
            var goblin = GetOrCreateGoblinDefinition();
            BossDefinitionAsset.Add At(float x, float z) => new BossDefinitionAsset.Add { enemy = goblin, offset = new Vector3(x, 0f, z) };
            return WithRace(GetOrCreate<BossDefinitionAsset>("Bosses", "Goblin King", a => a.Set("Goblin King", health: 2400, speed: 2.4f, stop: 2.2f, xp: 800,
                new[]
                {
                    BossAttack(BossAttackKind.Sweep, damage: 26, windup: 1.0f, cooldown: 1.2f, range: 5.5f, arc: 140f),
                    BossAttack(BossAttackKind.Slam, damage: 34, windup: 1.2f, cooldown: 1.6f, radius: 4.5f),
                    BossAttack(BossAttackKind.Charge, damage: 30, windup: 1.1f, cooldown: 1.8f, range: 16f, radius: 1.4f, speed: 12f),
                },
                new[] { At(-5f, 0f), At(5f, 0f), At(-3f, -4f), At(3f, -4f), At(-3f, 4f), At(3f, 4f) },
                enrageAt: 50, enragedTime: 75, turnRate: 55f)), GetOrCreateGoblinRace());
        }

        /// <summary>
        /// The first raid gate (ticket 29), for up to ten: a short way in (a barracks fight with a checkpoint, then an
        /// antechamber checkpoint) and the Goblin King's throne hall, wide enough for groups to split to its four
        /// corners. Crystals stand in the corners (one per three players present), the shelter moves round the hall.
        /// </summary>
        private static GateDefinitionAsset GetOrCreateGoblinKingRaid(ModifierDefinitionAsset[] rewardPool)
        {
            var goblin = GetOrCreateGoblinDefinition();
            var hobgoblin = GetOrCreateHobgoblinDefinition();
            var entrance = GetOrCreateRoom("Entrance Hall", 10f, 10f, checkpoint: false);
            var corridor = GetOrCreateRoom("Corridor", 4f, 8f, checkpoint: false);
            var barracks = Room(GetOrCreateRoom("Raid Barracks", 20f, 22f, checkpoint: true), GetOrCreateEncounter("Raid Barracks",
                At(goblin, -6f, 3f), At(goblin, 6f, 3f), At(goblin, -3f, 7f), At(goblin, 3f, 7f), At(hobgoblin, -5f, 10f), At(hobgoblin, 5f, 10f),
                At(GetOrCreateSkeletonArcher(), -7f, 8f), At(GetOrCreateSkeletonSwordsman(), 7f, 8f))); // ticket 111: goblins and skeletons
            var antechamber = Room(GetOrCreateRoom("Antechamber", 8f, 8f, checkpoint: true));
            var throne = Room(GetOrCreateRoom("Throne Hall", 36f, 36f, checkpoint: false),
                GetOrCreateBossEncounter("Throne Hall", GetOrCreateGoblinKing(), new Vector3(0f, 0f, 2f)));
            return GetOrCreate<GateDefinitionAsset>("Gates", "Goblin King Raid", a =>
            {
                a.Set("battlefield", "The Battlefield", new[] { Room(entrance), Room(corridor), barracks, Room(corridor), antechamber, throne }, rewardPool);
                a.SetRankAndIntel("C", $"[Guild notice: the Battlefield, where goblins and the risen hold the field under the Goblin King. Break his crystals, then shelter from his blast: {TextSceneAsset.Unwritten}]");
                a.Rework("battlefield", "The Battlefield", "C", 65); // ticket 111: it carries the C to B rank-up quest; the quest makes the King enrage earlier
                a.SetRaid(new GateDefinitionAsset.RaidSettings
                {
                    isRaid = true,
                    crystal = GetOrCreateRaidCrystal(),
                    crystalPlaces = new[] { new Vector3(-13f, 0f, -12f), new Vector3(13f, 0f, 12f), new Vector3(13f, 0f, -12f), new Vector3(-13f, 0f, 12f) },
                    playersPerCrystal = 2, // ticket 111: one crystal for each two hunters, at least one, for a normal party
                    crystalRegrowSeconds = 8f,
                    shelterAtHealthPercent = 35,
                    firstShelterAfterSeconds = 2f,
                    shelterEverySeconds = 12f,
                    shelterWindupSeconds = 4f,
                    shelterRadius = 3.5f,
                    shelterDamagePercent = 80,
                    shelterPlaces = new[] { new Vector3(10f, 0f, 9f), new Vector3(-10f, 0f, -9f), new Vector3(-10f, 0f, 10f), new Vector3(10f, 0f, -10f) },
                });
            });
        }

        /// <summary>
        /// Ticket 111: the board-only Goblin King raid (ticket 29) becomes the Battlefield, a rank C gate with the C to B rank-up quest. An asset made
        /// before is reworked once (its id still the old one); a fresh project already has it. Its barracks gain the skeletons, and a crystal is for
        /// each two hunters, not three.
        /// </summary>
        private static void ReworkTheRaidAsTheBattlefield(GateDefinitionAsset[] gates)
        {
            var old = gates.FirstOrDefault(g => g.Id == "goblin-king-raid");
            if (old != null)
            {
                old.Rework("battlefield", "The Battlefield", "C", 65);
                old.SetRankAndIntel("C", $"[Guild notice: the Battlefield, where goblins and the risen hold the field under the Goblin King. Break his crystals, then shelter from his blast: {TextSceneAsset.Unwritten}]");
                var raid = old.Raid;
                raid.playersPerCrystal = 2;
                old.SetRaid(raid);
                EditorUtility.SetDirty(old);
            }
            var barracks = AssetDatabase.FindAssets("t:EncounterAsset").Select(g => AssetDatabase.LoadAssetAtPath<EncounterAsset>(AssetDatabase.GUIDToAssetPath(g)))
                .FirstOrDefault(e => e != null && e.name == "RaidBarracks");
            if (barracks != null && barracks.Spawns.All(s => s.enemy == null || !s.enemy.name.StartsWith("Skeleton")))
            {
                var spawns = barracks.Spawns.ToList();
                spawns.Add(new EncounterAsset.Spawn { enemy = GetOrCreateSkeletonArcher(), offset = new Vector3(-7f, 0f, 8f) });
                spawns.Add(new EncounterAsset.Spawn { enemy = GetOrCreateSkeletonSwordsman(), offset = new Vector3(7f, 0f, 8f) });
                barracks.Set(spawns.ToArray());
                EditorUtility.SetDirty(barracks);
            }
        }

        /// <summary>Ticket 111: the scene that plays on entering the Battlefield through its rank-up quest. Blank lines: the words are the developer's.</summary>
        private static TextSceneAsset GetOrCreateBattlefieldQuestScene(GateDefinitionAsset battlefield)
        {
            TextSceneAsset.Line Blank(string who, string what) => new TextSceneAsset.Line { speaker = who, text = $"[{what}: {TextSceneAsset.Unwritten}]" };
            return GetOrCreate<TextSceneAsset>("Scenes", "Battlefield Quest", a => a.Set("battlefield-quest", StoryTrigger.RankUpQuestTaken, new[]
            {
                Blank("", "Narration: the party takes the guild's rank-up quest and crosses to the Battlefield"),
                Blank("[Guild NPC]", "What the guild asks of the party, and what the Goblin King has gathered"),
            }, forGate: battlefield));
        }

        /// <summary>Ticket 111: the Watchtower event, told at home after any clear of the Battlefield, quest or not.</summary>
        private static TextSceneAsset GetOrCreateWatchtowerScene(GateDefinitionAsset battlefield)
        {
            TextSceneAsset.Line Blank(string who, string what) => new TextSceneAsset.Line { speaker = who, text = $"[{what}: {TextSceneAsset.Unwritten}]" };
            return GetOrCreate<TextSceneAsset>("Scenes", "Watchtower", a => a.Set("watchtower", StoryTrigger.GateCleared, new[]
            {
                Blank("", "Narration: with the Battlefield won, the Watchtower in the hills can be reached"),
                Blank("[Guild NPC]", "What the guild knows of the Watchtower, and why it was shut"),
            }, forGate: battlefield));
        }

        /// <summary>
        /// The first story scene (ticket 20): it plays the first time a host's world reaches the hub.
        /// Every line is a blank marker: the words are the developer's to write (ticket 16).
        /// </summary>
        private static TextSceneAsset GetOrCreateArrivalScene()
        {
            TextSceneAsset.Line Blank(string who, string what) => new TextSceneAsset.Line
            {
                speaker = who, text = $"[{what}: {TextSceneAsset.Unwritten}]",
            };
            return GetOrCreate<TextSceneAsset>("Scenes", "Arrival", a => a.Set("arrival", StoryTrigger.FirstHubArrival, new[]
            {
                Blank("", "Narration: arriving at the guild hall"),
                Blank("[Guild NPC]", "A guild member greets the new E-rank hunter"),
                Blank("[Guild NPC]", "Points the hunter to the gate board"),
            }));
        }

        /// <summary>
        /// The friends' story scenes (ticket 52): the bot teammates set out with the hunter, then talk with them as the ranks go
        /// up, and little by little the hunter's past and the missing older sibling come out. Every line sits in a friend's seat
        /// (one per class; only the friends in the party speak), and every line is a blank marker: the words are the developer's.
        /// </summary>
        private static IEnumerable<TextSceneAsset> GetOrCreateFriendScenes()
        {
            var beats = new (string id, string title, StoryTrigger trigger, string rank, string narration, string what)[]
            {
                ("friends-set-out", "Friends Set Out", StoryTrigger.FirstHubArrival, null, "Narration: the hunter's friends set out with them", "greets the hunter and says why they came along"),
                ("friends-d", "Friends After D", StoryTrigger.RankPromotion, "D", "Narration: after the D-rank licence, the friends sit down together", "asks the hunter why they hunt at all; what the hunter's old life was like"),
                ("friends-c", "Friends After C", StoryTrigger.RankPromotion, "C", "Narration: after the C-rank licence, a quiet night between gates", "talks of the hunter's missing older sibling, and what is known of where they went"),
                ("friends-b", "Friends After B", StoryTrigger.RankPromotion, "B", "Narration: after the B-rank licence, a clue turns up", "says what they make of the clue, and what they each hope to find"),
                ("friends-a", "Friends After A", StoryTrigger.RankPromotion, "A", "Narration: after the A-rank licence, the search closes in", "tells the hunter they will see it through, whatever the sibling's trail turns out to be"),
            };
            foreach (var beat in beats)
            {
                var b = beat;
                yield return GetOrCreate<TextSceneAsset>("Scenes", b.title, a =>
                {
                    var lines = new List<TextSceneAsset.Line>
                    {
                        new TextSceneAsset.Line { speaker = "", text = $"[{b.narration}: {TextSceneAsset.Unwritten}]" },
                    };
                    foreach (var classId in HunterSystem.Netcode.FriendCast.ClassIds)
                        lines.Add(new TextSceneAsset.Line { speaker = HunterSystem.Netcode.FriendCast.Seat(classId), text = $"[The {classId} friend {b.what}: {TextSceneAsset.Unwritten}]" });
                    lines.Add(new TextSceneAsset.Line { speaker = "[Hunter]", text = $"[The hunter answers: {TextSceneAsset.Unwritten}]" });
                    a.Set(b.id, b.trigger, lines.ToArray(), forRank: b.rank);
                });
            }
        }

        /// <summary>The friends' short lines in runs (ticket 52): one for entering a gate and one for clearing it, per class, all blank.</summary>
        private static FriendLinesAsset GetOrCreateFriendLines() => GetOrCreate<FriendLinesAsset>("Friends", "Friend Lines", a =>
            a.Set(HunterSystem.Netcode.FriendCast.ClassIds.SelectMany(classId => new[]
            {
                new FriendLinesAsset.Entry { classId = classId, moment = FriendMoment.EnteringGate, text = $"[The {classId} friend on entering a gate: {TextSceneAsset.Unwritten}]" },
                new FriendLinesAsset.Entry { classId = classId, moment = FriendMoment.ClearingGate, text = $"[The {classId} friend on clearing a gate: {TextSceneAsset.Unwritten}]" },
            }).ToArray()));

        /// <summary>
        /// The rank promotion scenes (ticket 25), D to A: each plays once the host's world is promoted and the party
        /// is home. Blank markers: the words are the developer's (ADR 0009). The S promotion belongs to the S story.
        /// </summary>
        private static IEnumerable<TextSceneAsset> GetOrCreatePromotionScenes()
        {
            TextSceneAsset.Line Blank(string who, string what) => new TextSceneAsset.Line
            {
                speaker = who, text = $"[{what}: {TextSceneAsset.Unwritten}]",
            };
            var opens = new Dictionary<string, string>
            {
                ["D"] = "work in Fenward mire, and the first mount",
                ["C"] = "harder work in the regions the hunter knows",
                ["B"] = "work on the Ashen steppe",
                ["A"] = "A-rank gates in the regions the hunter knows",
            };
            foreach (var rank in opens)
                yield return GetOrCreate<TextSceneAsset>("Scenes", $"Promotion {rank.Key}", a => a.Set($"promotion-{rank.Key.ToLowerInvariant()}", StoryTrigger.RankPromotion, new[]
                {
                    Blank("", $"Narration: the guild calls the hunter in for the {rank.Key}-rank licence"),
                    Blank("[Guild NPC]", $"The guild grants the {rank.Key}-rank licence"),
                    Blank("[Guild NPC]", $"What the {rank.Key}-rank licence opens: {rank.Value}"),
                }, forRank: rank.Key));
        }

        // --- Specialties (ticket 26) ---------------------------------------------------------------

        /// <summary>
        /// One of the Warrior's trials (ticket 26): a gate at <paramref name="rank"/> (D or B) the guild posts on the board
        /// (it has no site on the map). Clearing it as a Warrior of that rank unlocks that tier's specialty pick. Like
        /// every boss gate it gives a clear reward. Greybox content from the kit, ending with the Warlord: the D trial
        /// a goblin den, the B trial a bigger proving ground of hobgoblins.
        /// </summary>
        private static GateDefinitionAsset GetOrCreateTrial(string className, string rank, ModifierDefinitionAsset[] rewardPool)
        {
            var goblin = GetOrCreateGoblinDefinition();
            var hobgoblin = GetOrCreateHobgoblinDefinition();
            var entrance = GetOrCreateRoom("Entrance Hall", 10f, 10f, checkpoint: false);
            var corridor = GetOrCreateRoom("Corridor", 4f, 8f, checkpoint: false);
            var fight = rank == "D"
                ? Room(GetOrCreateRoom("Goblin Den", 14f, 18f, checkpoint: true), GoblinDenEncounter())
                : Room(GetOrCreateRoom("Proving Ground", 18f, 22f, checkpoint: true), GetOrCreateEncounter("Proving Ground",
                    At(hobgoblin, -5f, 4f), At(hobgoblin, 5f, 4f), At(hobgoblin, -3f, 9f), At(hobgoblin, 3f, 9f),
                    At(goblin, -7f, 7f), At(goblin, 7f, 7f), At(goblin, 0f, 11f)));
            var antechamber = Room(GetOrCreateRoom("Antechamber", 8f, 8f, checkpoint: true));
            return GetOrCreate<GateDefinitionAsset>("Gates", $"{className} Trial {rank}", a =>
            {
                a.Set($"{className.ToLowerInvariant()}-trial-{rank.ToLowerInvariant()}", $"{className}'s {rank}-rank Trial", new[] { Room(entrance), Room(corridor), fight, Room(corridor), antechamber, WarlordChamber() }, rewardPool);
                a.SetRankAndIntel(rank, $"[Guild notice: the {className}'s {rank}-rank trial, for {rank}-rank {className}s: {TextSceneAsset.Unwritten}]");
            });
        }

        /// <summary>
        /// The Warrior's specialty tree (ticket 26), set once on the class asset if it has none: two at D, and two at B under
        /// each D one. The path Vanguard (D) then Berserker (B) is built; the rest are stubs, shown but not pickable until
        /// they have skills or passives. The names are working names.
        /// </summary>
        private static void GiveWarriorItsSpecialties(ClassDefinitionAsset warrior, GateDefinitionAsset[] trials, ModifierDefinitionAsset[] passives)
        {
            if (warrior.TrialGates.Count > 0 || warrior.Specialties.Count > 0) return; // the Inspector's values stand
            ClassDefinitionAsset.Specialty Stub(string id, string name, string rank, string parent) => new ClassDefinitionAsset.Specialty
            {
                id = id, displayName = name, rank = rank, parent = parent, passives = new ModifierDefinitionAsset[0],
                description = $"Not built yet: a {rank}-rank Warrior branch (ticket 26 builds Vanguard, then Berserker, first).",
            };
            warrior.SetSpecialties(trials, new[]
            {
                new ClassDefinitionAsset.Specialty
                {
                    id = "vanguard", displayName = "Vanguard", rank = "D",
                    description = "Leads the charge. Physical skills hit 10% harder, Shield Bash comes back sooner and reaches further, and a new skill: Overhead Smash, a heavy blow straight ahead.",
                    passives = passives.Where(p => p.Id.StartsWith("vanguard-")).ToArray(),
                },
                Stub("sentinel", "Sentinel", "D", null),
                new ClassDefinitionAsset.Specialty
                {
                    id = "berserker", displayName = "Berserker", rank = "B", parent = "vanguard",
                    description = "All-out offence. Melee skills hit 20% harder, Whirlwind comes back sooner and reaches further, and two new skills: Cleave, a huge swing on a short cooldown, and Earthsplitter (level 62), a quake you can charge.",
                    passives = passives.Where(p => p.Id.StartsWith("berserker-")).ToArray(),
                },
                Stub("champion", "Champion", "B", "vanguard"),
                Stub("guardian", "Guardian", "B", "sentinel"),
                Stub("bulwark", "Bulwark", "B", "sentinel"),
            });
            EditorUtility.SetDirty(warrior);
        }

        /// <summary>A trial's scene (ticket 26): plays after the first clear of that trial in a world. Blank markers (ADR 0009).</summary>
        private static TextSceneAsset GetOrCreateTrialScene(GateDefinitionAsset trial, string className)
        {
            TextSceneAsset.Line Blank(string who, string what) => new TextSceneAsset.Line
            {
                speaker = who, text = $"[{what}: {TextSceneAsset.Unwritten}]",
            };
            return GetOrCreate<TextSceneAsset>("Scenes", $"{className} Trial {trial.Rank} Cleared", a => a.Set($"{trial.Id}-cleared", StoryTrigger.GateCleared, new[]
            {
                Blank("", $"Narration: back at the guild after the {className}'s {trial.Rank}-rank trial"),
                Blank("[Guild NPC]", "The guild says the trial is passed"),
                Blank("[Guild NPC]", $"The paths a {trial.Rank}-rank {className} can take from here, and that the choice is for good"),
            }, forGate: trial));
        }

        /// <summary>A settings asset at a fixed path, created with its field defaults if missing and never overwritten.</summary>
        private static T GetOrCreateSingle<T>(string path) where T : ScriptableObject
        {
            EnsureFolder("Assets", "Data");
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset; // keep any tuning done in the Inspector

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Loads <c>Assets/Data/subfolder/Name.asset</c>, or creates it with <paramref name="initialise"/>. Existing assets are never overwritten.</summary>
        private static T GetOrCreate<T>(string subfolder, string displayName, System.Action<T> initialise) where T : ScriptableObject
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder(DataFolder, subfolder);
            // File names keep letters and digits only ("Hunter's Javelin" -> HuntersJavelin.asset).
            var fileName = new string(displayName.Where(char.IsLetterOrDigit).ToArray());
            var path = $"{DataFolder}/{subfolder}/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset; // keep any tuning done in the Inspector

            asset = ScriptableObject.CreateInstance<T>();
            initialise(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder)) AssetDatabase.CreateFolder("Assets/Art", "Materials");
            var path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = GraphicsSettings.currentRenderPipeline != null
                    ? GraphicsSettings.currentRenderPipeline.defaultShader
                    : Shader.Find("Universal Render Pipeline/Lit");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            RenderLookSetup.ApplyMaterialLook(material, name); // smoothness, metallic and glow on purpose (ticket 80)
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
