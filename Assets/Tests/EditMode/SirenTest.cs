using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 98: the siren's telegraphed song pulls hunters in her cone toward her; a dodge or leaving the cone breaks it.</summary>
    public class SirenTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        private static readonly EnemyDefinition SirenEnemy = new EnemyDefinition
        {
            Name = "Siren", MaxHealth = 100, MoveSpeed = 0f, StopDistance = 1f, AttackDamage = 0, AttackRange = 0f, AttackWindupSeconds = 1f, AttackCooldownSeconds = 4f, XpReward = 0,
            Siren = new SirenDefinition { Range = 9f, ArcDegrees = 70f, PullSeconds = 1f, PullSpeed = 4f, KeepDistance = 7f },
        };

        private static SimulationConfig Config() => new SimulationConfig { TickRate = 60, PlayerMoveSpeed = 5f };

        /// <summary>A siren at the origin facing +Z, and hunters where given.</summary>
        private static SimulationWorld World(out EnemyId siren, params Vec3[] players)
        {
            var world = new SimulationWorld(Config());
            for (var i = 0; i < players.Length; i++) world.AddPlayer(new PlayerId(i + 1), players[i]);
            siren = world.SpawnEnemy(SirenEnemy, Vec3.Zero);
            return world;
        }

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks = 1, Dictionary<PlayerId, PlayerCommand> commands = null)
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
        public void SheSingsAtSomeoneInReachWithATelegraphFirst()
        {
            var world = World(out var siren, new Vec3(0f, 0f, 7f));

            var events = Step(world, 5);

            var started = events.OfType<EnemyAttackStarted>().Single();
            Assert.That(started.Enemy, Is.EqualTo(siren));
            Assert.That(started.LandsAtTick - started.Tick, Is.EqualTo(60), "a second to read it");
        }

        [Test]
        public void AHunterInTheConeIsPulledTowardHerAndStopsAtHer()
        {
            var world = World(out _, new Vec3(0f, 0f, 7f));
            Step(world, 66); // the song lands
            var before = world.GetPlayer(A).Position.Z;

            Step(world, 20);

            Assert.That(world.GetPlayer(A).Position.Z, Is.LessThan(before - 0.5f), "dragged toward her");
            Step(world, 120);
            Assert.That(world.GetPlayer(A).Position.Z, Is.GreaterThan(1.1f), "the pull ends: nobody is dragged through her");
            var stopped = world.GetPlayer(A).Position.Z;
            Step(world, 10);
            Assert.That(world.GetPlayer(A).Position.Z, Is.EqualTo(stopped).Within(0.01f).Or.GreaterThan(stopped), "no pull once it is over");
        }

        [Test]
        public void SomeoneOutOfTheConeIsLeftAlone()
        {
            var world = World(out _, new Vec3(0f, 0f, 7f), new Vec3(7f, 0f, 1f)); // B is off to her side, 80 degrees from where she faces
            Step(world, 66);
            var before = world.GetPlayer(B).Position;

            Step(world, 20);

            Assert.That((world.GetPlayer(B).Position - before).Length, Is.LessThan(0.01f));
        }

        [Test]
        public void ADodgeBreaksThePull()
        {
            var world = World(out _, new Vec3(0f, 0f, 7f));
            Step(world, 66);
            Step(world, 5);
            var pulled = world.GetPlayer(A).Position.Z;
            Assert.That(pulled, Is.LessThan(7f));

            Step(world, 1, new Dictionary<PlayerId, PlayerCommand> { [A] = new PlayerCommand(1f, 0f, dodge: true) });
            Step(world, 30);

            Assert.That(world.GetPlayer(A).Position.Z, Is.GreaterThan(pulled - 0.3f), "no longer dragged once they dodged");
        }

        [Test]
        public void ADodgeThatMeetsTheSongTakesNoPull()
        {
            var world = World(out _, new Vec3(0f, 0f, 7f));
            Step(world, 60 - 6); // just before it lands
            var events = Step(world, 14, new Dictionary<PlayerId, PlayerCommand> { [A] = new PlayerCommand(1f, 0f, dodge: true) });

            Assert.That(events.OfType<AttackDodged>(), Is.Not.Empty);
        }

        [Test]
        public void ASnapshotMidSongCarriesTheEnemyAndThePull()
        {
            var world = World(out _, new Vec3(0f, 0f, 7f));
            Step(world, 66);
            Step(world, 5);

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            Assert.That(guest.GetPlayer(A).Position.Z, Is.EqualTo(world.GetPlayer(A).Position.Z).Within(1e-4f));
            var next = Step(guest, 10);
            var onHost = Step(world, 10);
            Assert.That(guest.GetPlayer(A).Position.Z, Is.EqualTo(world.GetPlayer(A).Position.Z).Within(1e-3f), "the pull carries on the same way");
        }

        [Test]
        public void ASirenNeedsAReachAndAConeAndIsOnlyASiren()
        {
            var bad = new EnemyDefinition { Name = "Bad", MaxHealth = 10, MoveSpeed = 0f, Siren = new SirenDefinition { Range = 5f, KeepDistance = 9f } };
            var config = Config();
            config.Gates = new[] { new GateDefinition { Id = "g", Name = "G", Rooms = { new RoomDefinition { Spawns = { new RoomSpawn(bad, Vec3.Zero) } } } } };
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
