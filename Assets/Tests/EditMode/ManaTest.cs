using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 118: skills cost mana; none comes back in a gate; out of one it refills; a revive is at half health and no mana.</summary>
    public class ManaTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static readonly SkillDefinition Nova = new SkillDefinition
        {
            Id = "nova", Name = "Nova", Effect = SkillEffectKind.Area, Damage = 5, Radius = 3f, CooldownSeconds = 0.1f, ManaCost = 40, Tags = new[] { "area" },
        };

        private static SimulationConfig Config(float refill = 0f) => new SimulationConfig
        { KnowEverySkillAtStart = true,
            TickRate = 60, PlayerMaxMana = 100, OutOfGateRefillSeconds = refill, ReviveHealthPercent = 50,
            StatEffects = new StatEffectsDefinition { ManaPerIntelligence = 10 },
            Skills = new[] { Nova },
            Hub = new HubDefinition { Centre = new Vec3(-80f, 0f, 0f), Width = 20f, Length = 16f, BoardOffset = new Vec3(0f, 0f, 6f) },
            Gates = new[] { new GateDefinition { Id = "den", Name = "Den", Rooms = { new RoomDefinition { Width = 10f, Length = 10f, Spawns = { new RoomSpawn(new EnemyDefinition { Name = "Dummy", MaxHealth = 100000, MoveSpeed = 0f, AttackDamage = 0 }, Vec3.Zero) } } } } },
        };

        private static SimulationWorld World(SimulationConfig config = null)
        {
            var world = new SimulationWorld(config ?? Config());
            world.AddPlayer(P, Vec3.Zero);
            return world;
        }

        private static void Step(SimulationWorld world, int ticks = 1, PlayerCommand? command = null)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = command ?? PlayerCommand.None });
        }

        private static readonly PlayerCommand Use = new PlayerCommand(0f, 0f, useSkillSlot: 0);

        private static void Learn(SimulationWorld world) { } // a skill with unlock level 1 is a starter: on the bar already

        [Test]
        public void AHunterStartsFullAndIntelligenceRaisesTheMaximum()
        {
            var world = World();
            Step(world);
            Assert.That((world.GetPlayer(P).Mana, world.GetPlayer(P).MaxMana), Is.EqualTo((100, 100)));

            world.SetStatsForTesting(P, Stat.Intelligence, 13);
            Step(world, 2);
            Assert.That(world.GetPlayer(P).MaxMana, Is.EqualTo(130), "10 a point above the start");
        }

        [Test]
        public void UsingASkillSpendsItsCostAndWithoutTheManaItIsRefused()
        {
            var world = World();
            Learn(world);
            Step(world);

            var used = 0;
            for (var i = 0; i < 6; i++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = Use });
                used += world.Events.OfType<SkillUsed>().Count();
                Step(world, 10); // past the cooldown
            }

            Assert.That(used, Is.EqualTo(2), "100 mana at 40 a use");
            Assert.That(world.GetPlayer(P).Mana, Is.EqualTo(20));
        }

        [Test]
        public void ModifiersChangeTheCost()
        {
            var world = World();
            Learn(world);
            world.GrantModifier(P, new ModifierDefinition { Id = "thrift", Name = "Thrift", AppliesToTag = "area", ManaCostPercent = -50 });
            Step(world, 2);

            Assert.That(world.ManaCostOf(P, Nova), Is.EqualTo(20));
        }

        [Test]
        public void NoManaComesBackInAGateButItRefillsOutsideOne()
        {
            var world = World(Config(refill: 2f));
            Learn(world);
            Step(world);
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = Use });
            Step(world, 5);
            Assert.That(world.GetPlayer(P).Mana, Is.EqualTo(60).Or.LessThan(100), "spent");

            Step(world, 60 * 3);
            Assert.That(world.GetPlayer(P).Mana, Is.EqualTo(100), "outside a gate, full again after a few seconds");

            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = Use });
            world.StartGate("den");
            Step(world, 1);
            var after = world.GetPlayer(P).Mana;
            Step(world, 60 * 5);
            Assert.That(world.GetPlayer(P).Mana, Is.EqualTo(after), "in a gate nothing comes back");
        }

        [Test]
        public void ARevivedHunterIsBackAtHalfHealthAndNoMana()
        {
            var world = World();
            world.StartGate("den");
            Step(world, 2);
            world.DamagePlayerForTesting(P, 100000);
            Step(world, 2);
            Assert.That(world.GetPlayer(P).IsDefeated, Is.True);

            Step(world, 1, new PlayerCommand(0f, 0f, respawn: true));

            var me = world.GetPlayer(P);
            Assert.That(me.IsDefeated, Is.False);
            Assert.That(me.Health, Is.EqualTo(me.MaxHealth / 2));
            Assert.That(me.Mana, Is.Zero);
        }

        [Test]
        public void GuestsSeeTheHostsMana()
        {
            var world = World();
            Learn(world);
            Step(world);
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = Use });

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            Assert.That(guest.GetPlayer(P).Mana, Is.EqualTo(world.GetPlayer(P).Mana));
        }
    }
}
