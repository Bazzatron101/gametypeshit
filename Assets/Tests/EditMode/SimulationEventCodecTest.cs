using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The host sends its events to clients so they can show what happened on ticks they did not
    /// simulate themselves (another player's kill, an enemy's hit). Every event type must survive
    /// the trip intact.
    /// </summary>
    public class SimulationEventCodecTest
    {
        private static readonly SkillDefinition Slam = new SkillDefinition { Id = "slam", Name = "Slam", Effect = SkillEffectKind.Area };

        private static readonly GearDefinition Staff = new GearDefinition { Id = "staff", Name = "Staff", Slot = GearSlot.Weapon, Tags = new[] { "fire" } };

        private static SimulationConfig Config() => new SimulationConfig { Skills = new[] { Slam }, Gear = new[] { Staff } };

        private static readonly ModifierDefinition Ember = new ModifierDefinition
        {
            Id = "ember", Name = "Ember", AppliesToTag = "fire", ExplosionRadius = 2f, ExplosionDamagePercent = 50, DamagePercent = 20,
        };

        private static readonly PlayerId P = new PlayerId(2);
        private static readonly EnemyId E = new EnemyId(7);

        /// <summary>One of every event, with values that are not defaults.</summary>
        private static List<SimulationEvent> OneOfEach() => new List<SimulationEvent>
        {
            new AttackPerformed(11, P, AttackKind.Heavy),
            new AttackWindupStarted(12, P, AttackKind.Heavy, 30),
            new DamageDealt(13, P, E, 17, 83, Slam, isSecondary: true),
            new DamageDealt(13, P, E, 5, 78, racePercent: 150), // ticket 63: strong against its race
            new DamageDealt(13, P, E, 0, 78, blocked: true, brokeGuard: true), // ticket 66: the guard
            new DamageDealt(13, P, E, 4, 26, interruptedCast: true), // ticket 67
            new EnemyCastStarted(14, E, new EnemyId(8), 86),
            new EnemyHealed(15, E, new EnemyId(8), 12, 40),
            new EnemyBuffed(16, E, new EnemyId(8), 376),
            new DodgePerformed(14, P),
            new EnemyAttackStarted(15, E, P, 45),
            new PlayerDamaged(16, E, P, 9, 91),
            new AttackDodged(17, E, P),
            new PlayerDefeated(18, P, E),
            new XpGained(19, P, 60, E),
            new XpGained(19, P, 40, null),
            new PlayerLeveledUp(20, P, 3, 3),
            new StatPointAllocated(21, P, Stat.Agility, 12),
            new SkillUsed(22, P, Slam, 1, 4.5f, 3.25f, 0.75f, isCounter: true),
            new SkillChargeStarted(23, P, Slam, 1),
            new SkillChargeUnlocked(24, P, Slam),
            new SkillSlotChanged(25, P, 2, Slam),
            new SkillSlotChanged(25, P, 3, null),
            new ModifierGranted(26, P, Ember),
            new ModifierRevoked(27, P, "ember"),
            new SkillUnlocked(28, P, Slam, 4),
            new SkillUnlocked(28, P, Slam, null),
            new Explosion(29, P, Slam, new Vec3(1f, 2f, 3f), 2.5f),
            new ProjectileEnded(30, 44, true, new Vec3(-1f, 0f, 8f)),
            new EnemyDefeated(31, E, P),
            new RoomEntered(32, 3),
            new RoomCleared(33, 3),
            new CheckpointActivated(34, 2, P),
            new PlayerRevived(35, P, 2, 1),
            new PlayerRevived(35, P, -1, PlayerRevived.NoLimit),
            new GateWiped(36, 2),
            new GateRestarted(37, 4),
            new FloorChanged(38, 1),
            new CampMade(39, 3, 4, 80, 75, 100),
            new GateCleared(38, "goblin-warren"),
            new BossAttackStarted(39, E, BossAttackKind.Charge, new Vec3(1f, 0f, 2f), new Vec3(0f, 0f, 1f), 60),
            new BossEnraged(40, E),
            new GateRewardGranted(41, P, Ember),
            new GateRewardGranted(41, P, null),
            new GateRewardGranted(41, P, Staff),
            new GearEquipped(48, P, GearSlot.Weapon, "staff"),
            new GearUnequipped(49, P, GearSlot.Weapon, "staff"),
            new LookChanged(50, P, new CharacterLook(3, Build.Slim)),
            new PetJoined(51, P, "kangaroo"), new SideQuestChanged(53, "leak", 2), new FerryCrossed(54, "isles", true), new AnimalProduceTaken(55, P, E, "venison", 2), new WareBought(56, P, "Sciacca/smithy", "iron-sword", 120), new PurchaseRefused(57, P, "Sciacca/smithy", "iron-sword", PurchaseRefusal.BagFull), new PetLeveledUp(52, P, "kangaroo", 2),
            new GateFound(51, "bridge", P),
            new MountChanged(52, P, true),
            new MountGranted(53, P),
            new RankPromoted(54, "D", P),
            new SpecialtyUnlocked(55, P, "warrior", "D"),
            new SpecialtyChosen(56, P, "berserker"),
            new PlayerHealed(57, P, 30, 90, P, null),
            new SummonAppeared(60, 3, P, Slam, new Vec3(1f, 0f, 2f)),
            new SummonDamaged(58, 3, new EnemyId(4), 12, 20),
            new SummonEnded(59, 3, false),
            new ReadyChanged(42, P, true),
            new ReturnedToHub(43, "goblin-warren", true),
            new StorySceneStarted(44, "arrival"),
            new PlayerJumped(45, P),
            new AttackJumped(46, E, P),
            new GateRewardGranted(47, P, Ember, isDuplicate: true),
            new ItemSold(48, P, "ember", "guild", 50),
            new FusionAttempted(49, P, "scroll-steam"), new FusionAttempted(49, P, null),
            new ItemCrafted(49, P, "recipe", "blade#Epic"), new ItemCrafted(49, P, "recipe", null),
            new RaidShieldRaised(61, E, 4),
            new RaidCrystalsRegrew(62, 2),
            new RaidShieldBroken(63, E),
            new RaidFinalPhase(64, E),
            new RaidShelterMarked(65, E, new Vec3(3f, 0f, -4f), 3.5f, 300),
            new RaidBlastLanded(66, E, 3),
        };

        [Test]
        public void EveryEventTypeIsCovered()
        {
            var all = typeof(SimulationEvent).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(SimulationEvent).IsAssignableFrom(t));
            Assert.That(OneOfEach().Select(e => e.GetType()).Distinct(), Is.EquivalentTo(all),
                "a new event type needs encoding (and a line in OneOfEach)");
        }

        [Test]
        public void EventsSurviveEncodingWithEveryValue()
        {
            var original = OneOfEach();

            var decoded = SimulationEventCodec.Decode(SimulationEventCodec.Encode(original), Config());

            Assert.That(decoded.Count, Is.EqualTo(original.Count));
            for (var i = 0; i < original.Count; i++)
            {
                Assert.That(decoded[i].GetType(), Is.EqualTo(original[i].GetType()));
                foreach (var property in original[i].GetType().GetProperties())
                {
                    Assert.That(Comparable(property.GetValue(decoded[i])), Is.EqualTo(Comparable(property.GetValue(original[i]))),
                        $"{original[i].GetType().Name}.{property.Name}");
                }
            }
        }

        [Test]
        public void SkillsResolveToTheReceivingSidesOwnDefinitions()
        {
            var config = Config();
            var decoded = SimulationEventCodec.Decode(SimulationEventCodec.Encode(new[] { new SkillChargeUnlocked(1, P, Slam) }), config);

            Assert.That(((SkillChargeUnlocked)decoded[0]).Skill, Is.SameAs(config.Skills[0]));
        }

        [Test]
        public void AnUnknownSkillOrGarbageIsRejectedAsMalformed()
        {
            var other = new SkillDefinition { Id = "nope" };
            var bytes = SimulationEventCodec.Encode(new[] { new SkillChargeUnlocked(1, P, other) });

            Assert.Throws<ArgumentException>(() => SimulationEventCodec.Decode(bytes, Config()));
            Assert.Throws<ArgumentException>(() => SimulationEventCodec.Decode(new byte[] { 1, 0, 0, 0, 99 }, Config()));
            Assert.Throws<ArgumentException>(() => SimulationEventCodec.Decode(bytes.Take(bytes.Length - 2).ToArray(), Config()));
        }

        /// <summary>Definitions compare by id (skills resolve to local copies; modifiers are rebuilt); a modifier also by its numbers.</summary>
        private static object Comparable(object value) => value switch
        {
            SkillDefinition s => "skill:" + s.Id,
            ModifierDefinition m => $"modifier:{m.Id}/{m.Name}/{m.AppliesToTag}/{m.PerWornTag}/{m.DamagePercent}/{m.ExplosionRadius}/{m.ExplosionDamagePercent}",
            GearDefinition g => "gear:" + g.Id,
            _ => value,
        };
    }
}
