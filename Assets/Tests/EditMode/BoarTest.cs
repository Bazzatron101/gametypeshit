using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The armoured boar (ticket 66), a shielded brute. Its armoured front stops most of a hit; from the side or
    /// back, hits land in full. Heavy attacks into the guard wear it down until it breaks, leaving the boar open
    /// for a few seconds. It turns slowly, so getting round it works, and its gore (after a long windup) lands
    /// only on someone still in front of it. The guard's state is in snapshots.
    /// </summary>
    public class BoarTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static EnemyDefinition Boar() => new EnemyDefinition
        {
            Name = "Armoured Boar", MaxHealth = 100000, MoveSpeed = 0f, StopDistance = 1.6f, XpReward = 0, Height = 1.4f,
            AttackDamage = 24, AttackRange = 2f, AttackWindupSeconds = 1.2f, AttackCooldownSeconds = 2.5f,
            Guard = new GuardDefinition { ArcDegrees = 140f, BlockPercent = 80, BreakDamage = 60, BrokenSeconds = 4f, TurnDegreesPerSecond = 90f },
        };

        private static SimulationConfig Config() => new SimulationConfig { TickRate = 60, PlayerMoveSpeed = 5f, PlayerMaxHealth = 100000 };

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks = 1, PlayerCommand? each = null)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = each ?? PlayerCommand.None });
                all.AddRange(world.Events);
            }
            return all;
        }

        /// <summary>The player at the origin and a boar 2 m north, facing them.</summary>
        private static SimulationWorld Pen(out EnemyId boar)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, Vec3.Zero);
            boar = world.SpawnEnemy(Boar(), new Vec3(0f, 0f, 2f));
            return world;
        }

        private static DamageDealt Hit(SimulationWorld world, EnemyId boar, int amount)
        {
            world.DamageEnemy(boar, P, amount);
            return Step(world).OfType<DamageDealt>().Single();
        }

        private static readonly PlayerCommand Heavy = new PlayerCommand(0f, 0f, heavyAttack: true, aimYawDegrees: 0f);

        [Test]
        public void ItsArmouredFrontBlocksMostOfAHit()
        {
            var world = Pen(out var boar);

            var hit = Hit(world, boar, 50);

            Assert.That(hit.Blocked, Is.True, "so it can show \"Blocked\"");
            Assert.That(hit.Amount, Is.EqualTo(10), "80% stopped");
        }

        [Test]
        public void FromBehindAHitLandsInFull()
        {
            var world = Pen(out var boar);

            world.PlacePlayer(P, new Vec3(0f, 0f, 4f)); // round the back before it can turn
            var hit = Hit(world, boar, 50);

            Assert.That(hit.Blocked, Is.False);
            Assert.That(hit.Amount, Is.EqualTo(50));
        }

        [Test]
        public void ItTurnsSlowlySoGettingRoundItWorks()
        {
            var world = Pen(out var boar);
            world.PlacePlayer(P, new Vec3(0f, 0f, 4f));

            Step(world, 30); // half a second at 90 degrees a second

            var facing = world.GetEnemy(boar).Facing;
            var turned = MathF.Acos(Math.Clamp(-facing.Z, -1f, 1f)) * 180f / MathF.PI; // from facing south, towards the player's old spot
            Assert.That(turned, Is.InRange(40f, 46f));
        }

        [Test]
        public void HeavyAttacksIntoTheGuardBreakItAndLeaveItOpen()
        {
            var world = Pen(out var boar);

            var events = new List<SimulationEvent>();
            for (var i = 0; i < 900 && !events.OfType<DamageDealt>().Any(d => d.BrokeGuard); i++) events.AddRange(Step(world, 1, Heavy));

            var hits = events.OfType<DamageDealt>().ToList();
            var breaker = hits.Last();
            Assert.That(breaker.BrokeGuard, Is.True, "the guard gave way");
            Assert.That(breaker.Blocked, Is.False, "and the hit that broke it landed in full");
            Assert.That(hits.Count, Is.GreaterThan(1), "it took more than one heavy");
            Assert.That(hits.Take(hits.Count - 1), Has.All.Matches<DamageDealt>(d => d.Blocked), "the ones before it were blocked");
            Assert.That(world.GetEnemy(boar).GuardBrokenAt(world.Tick + 1), Is.True);

            var open = Hit(world, boar, 50);
            Assert.That((open.Blocked, open.Amount), Is.EqualTo((false, 50)), "open from the front while broken");

            Step(world, 240); // its 4 s
            Assert.That(Hit(world, boar, 50).Blocked, Is.True, "and then the guard is back");
        }

        [Test]
        public void LightHitsDoNotWearTheGuard()
        {
            var world = Pen(out var boar);

            for (var i = 0; i < 20; i++) Assert.That(Hit(world, boar, 50).Blocked, Is.True);

            Assert.That(world.GetEnemy(boar).GuardWear, Is.Zero);
        }

        [Test]
        public void ItsGoreHasALongWindupAndLandsOnSomeoneInFront()
        {
            var world = Pen(out var boar);

            var events = Step(world, 120);

            var started = events.OfType<EnemyAttackStarted>().First();
            Assert.That(started.LandsAtTick - started.Tick, Is.EqualTo(72), "1.2 s to read it");
            Assert.That(events.OfType<PlayerDamaged>().First().Amount, Is.EqualTo(24));
        }

        [Test]
        public void GettingRoundItDuringTheWindupAvoidsTheGore()
        {
            var world = Pen(out var boar);
            var started = Step(world, 10).OfType<EnemyAttackStarted>().First();

            world.PlacePlayer(P, new Vec3(1.5f, 0f, 3.2f)); // beside and behind, still within its reach
            var events = Step(world, started.LandsAtTick - world.Tick + 5);

            Assert.That(events.OfType<PlayerDamaged>(), Is.Empty);
        }

        [Test]
        public void AWornOrBrokenGuardSurvivesASnapshot()
        {
            var world = Pen(out var boar);
            var events = new List<SimulationEvent>();
            while (!events.OfType<DamageDealt>().Any()) events.AddRange(Step(world, 1, Heavy)); // one heavy into the guard
            Assert.That(world.GetEnemy(boar).GuardWear, Is.GreaterThan(0));

            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(copy.GetEnemy(boar).GuardWear, Is.EqualTo(world.GetEnemy(boar).GuardWear));
            Assert.That(copy.GetEnemy(boar).Definition.Guard.BreakDamage, Is.EqualTo(60));
            var original = Step(world, 400, Heavy).OfType<DamageDealt>().Select(d => (d.Tick, d.Amount, d.Blocked, d.BrokeGuard)).ToList();
            var restored = Step(copy, 400, Heavy).OfType<DamageDealt>().Select(d => (d.Tick, d.Amount, d.Blocked, d.BrokeGuard)).ToList();

            Assert.That(restored, Is.EqualTo(original));
            Assert.That(original.Any(d => d.BrokeGuard), Is.True, "the guard broke on both, at the same moment");
            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()));
        }

        [Test]
        public void AGuardAllRoundIsRejected()
        {
            var boar = Boar();
            boar.Guard.ArcDegrees = 360f;
            var config = Config();
            config.Gates = new[] { new GateDefinition { Id = "g", Name = "g", Rooms = { new RoomDefinition { Width = 10f, Length = 10f, Spawns = { new RoomSpawn(boar, Vec3.Zero) } } } } };

            Assert.Throws<ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
