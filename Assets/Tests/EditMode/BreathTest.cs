using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 99: a dragon-kin brute's telegraphed fire breath.</summary>
    public class BreathTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        private static readonly EnemyDefinition Warden = new EnemyDefinition
        {
            Name = "Warden", MaxHealth = 500, MoveSpeed = 0f, StopDistance = 1.7f, AttackDamage = 20, AttackRange = 2f, AttackWindupSeconds = 1f, AttackCooldownSeconds = 2f, XpReward = 0,
            Breath = new BreathDefinition { Range = 7f, ArcDegrees = 60f, Damage = 25, WindupSeconds = 1f, CooldownSeconds = 5f },
        };

        private static SimulationConfig Config() => new SimulationConfig { TickRate = 60, PlayerMaxHealth = 500 };

        private static SimulationWorld World(params Vec3[] players)
        {
            var world = new SimulationWorld(Config());
            for (var i = 0; i < players.Length; i++) world.AddPlayer(new PlayerId(i + 1), players[i]);
            world.SpawnEnemy(Warden, Vec3.Zero); // facing +Z
            return world;
        }

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks, Dictionary<PlayerId, PlayerCommand> commands = null)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                world.Step(commands ?? new Dictionary<PlayerId, PlayerCommand>());
                all.AddRange(world.Events);
            }
            return all;
        }

        [Test]
        public void ItRearsWithATelegraphThenBurnsEveryoneInTheCone()
        {
            var world = World(new Vec3(0f, 0f, 5f), new Vec3(0.5f, 0f, 4f));

            var events = Step(world, 10);
            var started = events.OfType<EnemyAttackStarted>().Single();
            Assert.That(started.LandsAtTick - started.Tick, Is.EqualTo(60), "a second to read it");
            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(500), "nothing yet");

            events = Step(world, 60);
            Assert.That(events.OfType<PlayerDamaged>().Select(e => e.Target), Is.EquivalentTo(new[] { A, B }));
            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(475));
        }

        [Test]
        public void SomeoneOutsideTheConeOrBeyondItsReachIsUntouched()
        {
            var world = World(new Vec3(0f, 0f, 5f), new Vec3(6f, 0f, 1f));
            Step(world, 80);
            Assert.That(world.GetPlayer(B).Health, Is.EqualTo(500), "off to the side");
        }

        [Test]
        public void SteppingOutOfTheConeDuringTheWindupAvoidsIt()
        {
            var world = World(new Vec3(0f, 0f, 5f));
            Step(world, 10);
            world.PlacePlayer(A, new Vec3(5f, 0f, 3f));

            Step(world, 70);

            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(500));
        }

        [Test]
        public void ADodgeAsItLandsAvoidsItAndItBreathesOnlyOnItsCooldown()
        {
            var world = World(new Vec3(0f, 0f, 5f));
            Step(world, 52);
            var events = Step(world, 14, new Dictionary<PlayerId, PlayerCommand> { [A] = new PlayerCommand(0f, 0f, dodge: true) });
            Assert.That(events.OfType<AttackDodged>(), Is.Not.Empty);
            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(500));

            var again = Step(world, 120); // within its 5 s cooldown the next breath has not started
            Assert.That(again.OfType<EnemyAttackStarted>(), Is.Empty);
        }

        [Test]
        public void ASnapshotMidBreathCarriesItAndAnImpossibleBreathIsRefused()
        {
            var world = World(new Vec3(0f, 0f, 5f));
            Step(world, 20);
            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Step(guest, 60);
            Assert.That(guest.GetPlayer(A).Health, Is.EqualTo(475), "the guest's copy breathes the same");

            var bad = new EnemyDefinition { Name = "Bad", MaxHealth = 10, MoveSpeed = 0f, AttackRange = 5f, Breath = new BreathDefinition { Range = 3f } };
            var config = Config();
            config.Gates = new[] { new GateDefinition { Id = "g", Name = "G", Rooms = { new RoomDefinition { Spawns = { new RoomSpawn(bad, Vec3.Zero) } } } } };
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
