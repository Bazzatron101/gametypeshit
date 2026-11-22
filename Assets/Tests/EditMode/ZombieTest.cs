using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 96: a bloater's death cloud and a spitter's puddle.</summary>
    public class ZombieTest
    {
        private static readonly PlayerId A = new PlayerId(1);

        private static readonly EnemyDefinition Bloater = new EnemyDefinition
        {
            Name = "Bloater", MaxHealth = 50, MoveSpeed = 0f, AttackDamage = 0, AttackRange = 0f, XpReward = 0,
            Burst = new BurstDefinition { Radius = 3f, WarnSeconds = 1f, CloudSeconds = 3f, DamagePerSecond = 10 },
        };

        private static SimulationConfig Config() => new SimulationConfig { TickRate = 60, PlayerMaxHealth = 1000 };

        private static void Step(SimulationWorld world, int ticks, List<SimulationEvent> into = null)
        {
            for (var i = 0; i < ticks; i++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand>());
                into?.AddRange(world.Events);
            }
        }

        [Test]
        public void ABloaterBurstsWhereItFallsFirstAsAHarmlessWarningThenAsSickness()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, new Vec3(1f, 0f, 0f)); // standing right where it dies
            var bloater = world.SpawnEnemy(Bloater, Vec3.Zero);
            world.DamageEnemy(bloater, A, 1000);
            Step(world, 1);

            Assert.That(world.Hazards.Count, Is.EqualTo(1));
            Assert.That(world.Hazards[0].IsHarmful, Is.False, "the telegraph");
            var events = new List<SimulationEvent>();
            Step(world, 50, events);
            Assert.That(events.OfType<PlayerDamaged>(), Is.Empty, "nothing hurts during the warning");
            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(1000));

            Step(world, 60, events);
            Assert.That(events.OfType<PlayerDamaged>(), Is.Not.Empty, "then it does, over time");
            Assert.That(world.GetPlayer(A).Health, Is.LessThan(1000));

            world.PlacePlayer(A, new Vec3(20f, 0f, 0f));
            Step(world, 5);
            var outside = world.GetPlayer(A).Health;
            Step(world, 60);
            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(outside), "no harm outside the cloud");
        }

        [Test]
        public void TheCloudEndsAfterItsTime()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, new Vec3(30f, 0f, 0f));
            var bloater = world.SpawnEnemy(Bloater, Vec3.Zero);
            world.DamageEnemy(bloater, A, 1000);
            Step(world, 1);
            Assert.That(world.Hazards.Count, Is.EqualTo(1));

            Step(world, 60 + 180 + 5); // the warning, then three seconds

            Assert.That(world.Hazards, Is.Empty);
        }

        [Test]
        public void ASpittersShotLeavesAPuddleWhereItEnds()
        {
            var spitter = new EnemyDefinition
            {
                Name = "Spitter", MaxHealth = 20, MoveSpeed = 0f, StopDistance = 1f, AttackDamage = 5, AttackRange = 10f, AttackWindupSeconds = 0.5f, AttackCooldownSeconds = 2f, XpReward = 0,
                Ranged = new RangedAttackDefinition { PreferredDistance = 9f, RetreatDistance = 2f, ShotSpeed = 20f, ShotRange = 12f, ShotRadius = 0.4f, JumpClearance = 0.5f, PuddleSeconds = 3f, PuddleRadius = 1.5f, PuddleDamagePerSecond = 6 },
            };
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, new Vec3(0f, 0f, 9f));
            world.SpawnEnemy(spitter, Vec3.Zero);

            Step(world, 100);

            Assert.That(world.Hazards.Count, Is.GreaterThanOrEqualTo(1), "the shot made a puddle");
            Assert.That(world.Hazards[0].Position.Z, Is.InRange(7f, 12.5f), "where the shot ended, near the hunter");
        }

        [Test]
        public void SnapshotsCarryTheCloud()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, new Vec3(30f, 0f, 0f));
            var bloater = world.SpawnEnemy(Bloater, Vec3.Zero);
            world.DamageEnemy(bloater, A, 1000);
            Step(world, 90);

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            Assert.That(guest.Hazards.Count, Is.EqualTo(1));
            Assert.That(guest.Hazards[0].IsHarmful, Is.True);
        }

        [Test]
        public void ABadCloudIsRefused()
        {
            var bad = new EnemyDefinition { Name = "Bad", MaxHealth = 10, MoveSpeed = 0f, Burst = new BurstDefinition { Radius = 3f, WarnSeconds = 0f } };
            var config = Config();
            config.Gates = new[] { new GateDefinition { Id = "g", Name = "G", Rooms = { new RoomDefinition { Spawns = { new RoomSpawn(bad, Vec3.Zero) } } } } };
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
