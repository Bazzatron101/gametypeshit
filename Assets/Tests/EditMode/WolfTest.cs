using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The dire wolf (ticket 65), a skirmisher. It circles its target, crouches (its telegraph), lunges along the line
    /// to where the target stood and bites the first player it reaches, then backs off and circles again before the
    /// next lunge. A pack spreads round its prey. A sidestep or a dodge avoids the lunge. Lunges are in snapshots.
    /// </summary>
    public class WolfTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static EnemyDefinition Wolf() => new EnemyDefinition
        {
            Name = "Dire Wolf", MaxHealth = 1000, MoveSpeed = 4.5f, StopDistance = 1.2f, XpReward = 0, Height = 1f,
            AttackDamage = 10, AttackRange = 1.1f, AttackWindupSeconds = 0.45f, AttackCooldownSeconds = 1.5f,
            Skirmisher = new SkirmisherDefinition { CircleDistance = 5f, LungeDistance = 7f, LungeSpeed = 12f, BackOffDistance = 3f, CircleSeconds = 1.5f },
        };

        private static SimulationConfig Config() => new SimulationConfig { TickRate = 60, PlayerMoveSpeed = 5f, PlayerMaxHealth = 1000 };

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks = 1, PlayerCommand? first = null)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = i == 0 && first.HasValue ? first.Value : PlayerCommand.None });
                all.AddRange(world.Events);
            }
            return all;
        }

        private static SimulationWorld Den(out EnemyId wolf, float distance = 10f)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, Vec3.Zero);
            wolf = world.SpawnEnemy(Wolf(), new Vec3(0f, 0f, distance));
            return world;
        }

        private static float Distance(SimulationWorld world, EnemyId wolf)
        {
            var a = world.GetEnemy(wolf).Position;
            var p = world.GetPlayer(P).Position;
            return MathF.Sqrt((a.X - p.X) * (a.X - p.X) + (a.Z - p.Z) * (a.Z - p.Z));
        }

        private static EnemyAttackStarted NextCrouch(SimulationWorld world)
        {
            for (var i = 0; i < 600; i++)
            {
                var started = Step(world).OfType<EnemyAttackStarted>().FirstOrDefault();
                if (started != null) return started;
            }
            Assert.Fail("the wolf never crouched");
            return null;
        }

        [Test]
        public void ItCrouchesThenLungesAndBites()
        {
            var world = Den(out var wolf);
            var crouch = NextCrouch(world);
            var before = world.GetEnemy(wolf).Position;
            var arrives = world.HitArrivesAtTick(crouch); // as a bot works it out, when it sees the crouch
            Assert.That(crouch.LandsAtTick - crouch.Tick, Is.EqualTo(27), "a crouch to read before it springs");
            Step(world, crouch.LandsAtTick - world.Tick - 1);
            Assert.That(world.GetEnemy(wolf).Position, Is.EqualTo(before), "it holds still while it crouches");

            var bite = Step(world, 60).OfType<PlayerDamaged>().First();

            Assert.That(bite.Attacker, Is.EqualTo(wolf));
            Assert.That(bite.Amount, Is.EqualTo(10));
            Assert.That(bite.Tick, Is.InRange(arrives - 1, arrives + 1), "when bots expect it");
        }

        [Test]
        public void AfterABiteItBacksOffAndCirclesBeforeTheNextLunge()
        {
            var world = Den(out var wolf);
            NextCrouch(world);
            var events = new List<SimulationEvent>();
            while (!events.OfType<PlayerDamaged>().Any()) events.AddRange(Step(world));
            var bitAt = world.Tick;
            var closest = Distance(world, wolf);

            Step(world, 20);
            Assert.That(Distance(world, wolf), Is.GreaterThan(closest + 1f), "it backed off");

            var next = NextCrouch(world);
            Assert.That(next.Tick - bitAt, Is.GreaterThanOrEqualTo(90), "it circled for its 1.5 s before the next lunge");
        }

        [Test]
        public void ASidestepAvoidsTheLunge()
        {
            var world = Den(out _);
            NextCrouch(world);

            world.PlacePlayer(P, new Vec3(3f, 0f, 0f)); // off the line it sprang along
            var events = Step(world, 60);

            Assert.That(events.OfType<PlayerDamaged>(), Is.Empty);
        }

        [Test]
        public void ADodgeThroughTheLungeAvoidsIt()
        {
            var world = Den(out _);
            var crouch = NextCrouch(world);
            Step(world, world.HitArrivesAtTick(crouch) - world.Tick - 3);

            var events = Step(world, 1, new PlayerCommand(0f, 1f, dodge: true)); // into it, along its line
            events.AddRange(Step(world, 30));

            Assert.That(events.OfType<PlayerDamaged>(), Is.Empty);
            Assert.That(events.OfType<AttackDodged>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void APackSpreadsRoundItsPrey()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, Vec3.Zero);
            var pack = new[]
            {
                world.SpawnEnemy(Wolf(), new Vec3(0f, 0f, 12f)), world.SpawnEnemy(Wolf(), new Vec3(1f, 0f, 12f)), world.SpawnEnemy(Wolf(), new Vec3(-1f, 0f, 12f)),
            };
            // Where each one first springs from, round the player.
            var springsFrom = new Dictionary<EnemyId, float>();
            for (var i = 0; i < 900 && springsFrom.Count < pack.Length; i++)
                foreach (var crouch in Step(world).OfType<EnemyAttackStarted>())
                    if (!springsFrom.ContainsKey(crouch.Enemy))
                    {
                        var at = world.GetEnemy(crouch.Enemy).Position;
                        springsFrom[crouch.Enemy] = MathF.Atan2(at.X, at.Z) * 180f / MathF.PI;
                    }

            Assert.That(springsFrom.Keys, Is.EquivalentTo(pack), "every wolf lunged");
            var angles = springsFrom.Values.Select(a => (a + 360f) % 360f).OrderBy(a => a).ToList();
            var gaps = new[] { angles[1] - angles[0], angles[2] - angles[1], 360f - (angles[2] - angles[0]) };
            Assert.That(gaps.Min(), Is.GreaterThan(60f), $"they spring from different sides, not in a line: {string.Join(", ", angles.Select(a => a.ToString("F0")))}");
        }

        [Test]
        public void ALungeInFlightSurvivesASnapshotAndBitesTheSame()
        {
            var world = Den(out var wolf);
            var crouch = NextCrouch(world);
            Step(world, crouch.LandsAtTick - world.Tick + 3);
            Assert.That(world.GetEnemy(wolf).IsCharging, Is.True, "mid-lunge");

            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(copy.GetEnemy(wolf).Definition.Skirmisher.LungeSpeed, Is.EqualTo(12f));
            var original = Step(world, 200).Select(e => e.GetType().Name + e.Tick).ToList();
            var restored = Step(copy, 200).Select(e => e.GetType().Name + e.Tick).ToList();

            Assert.That(restored, Is.EqualTo(original));
            Assert.That(original, Has.Some.StartsWith(nameof(PlayerDamaged)));
            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()));
        }

        [Test]
        public void BackingOffSurvivesASnapshot()
        {
            var world = Den(out var wolf);
            NextCrouch(world);
            while (!Step(world).OfType<PlayerDamaged>().Any()) { }
            Step(world, 5); // backing off now

            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Step(world, 150);
            Step(copy, 150);

            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()));
            Assert.That(copy.GetEnemy(wolf).Position, Is.EqualTo(world.GetEnemy(wolf).Position));
        }

        [Test]
        public void ALungeThatCouldNeverReachIsRejected()
        {
            var wolf = Wolf();
            wolf.Skirmisher.LungeDistance = 4f; // shorter than it circles at
            var config = Config();
            config.Gates = new[] { new GateDefinition { Id = "g", Name = "g", Rooms = { new RoomDefinition { Width = 10f, Length = 10f, Spawns = { new RoomSpawn(wolf, Vec3.Zero) } } } } };

            Assert.Throws<ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
