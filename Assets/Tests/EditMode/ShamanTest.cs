using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The goblin shaman (ticket 67), a support caster. It keeps back from the hunters and casts on an ally in range:
    /// the most hurt one gets a heal of a share of its maximum health; if nobody is hurt, one is strengthened (more
    /// damage, more speed) for a while. The cast is telegraphed, and a hit on the shaman during it interrupts it.
    /// Casts and strength are in snapshots.
    /// </summary>
    public class ShamanTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static EnemyDefinition Shaman() => new EnemyDefinition
        {
            Name = "Goblin Shaman", MaxHealth = 1000, MoveSpeed = 2.6f, StopDistance = 1.2f, XpReward = 0, Height = 1.6f, AttackDamage = 0, AttackRange = 0f,
            Support = new SupportDefinition
            {
                KeepDistance = 6f, CastRange = 8f, CastSeconds = 1.2f, CooldownSeconds = 4f, HealPercent = 25, BuffDamagePercent = 30, BuffSpeedPercent = 25, BuffSeconds = 6f,
            },
        };

        /// <summary>An ally that stands still unless given speed, and swings at anyone within 2 m.</summary>
        private static EnemyDefinition Goblin(int health = 100, float speed = 0f) => new EnemyDefinition
        {
            Name = "Goblin", MaxHealth = health, MoveSpeed = speed, StopDistance = 1.2f, XpReward = 0,
            AttackDamage = 10, AttackRange = 2f, AttackWindupSeconds = 0.5f, AttackCooldownSeconds = 1.5f,
        };

        private static SimulationConfig Config() => new SimulationConfig { TickRate = 60, PlayerMoveSpeed = 5f, PlayerMaxHealth = 100000 };

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks = 1)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand>());
                all.AddRange(world.Events);
            }
            return all;
        }

        private static T Next<T>(SimulationWorld world, List<SimulationEvent> seen = null, int maxTicks = 600) where T : SimulationEvent
        {
            for (var i = 0; i < maxTicks; i++)
            {
                var step = Step(world);
                seen?.AddRange(step);
                var found = step.OfType<T>().FirstOrDefault();
                if (found != null) return found;
            }
            Assert.Fail($"no {typeof(T).Name}");
            return null;
        }

        /// <summary>The player far off to the south; a shaman at the origin; allies where given.</summary>
        private static SimulationWorld Camp(out EnemyId shaman, params (EnemyDefinition, Vec3)[] allies)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, new Vec3(0f, 0f, -30f));
            shaman = world.SpawnEnemy(Shaman(), Vec3.Zero);
            foreach (var (definition, at) in allies) world.SpawnEnemy(definition, at);
            return world;
        }

        private static void Hurt(SimulationWorld world, EnemyId enemy, int amount)
        {
            world.DamageEnemy(enemy, P, amount);
            Step(world);
        }

        [Test]
        public void ItHealsTheMostHurtAllyInRangeByAShareOfItsHealth()
        {
            var world = Camp(out var shaman, (Goblin(200), new Vec3(2f, 0f, 0f)), (Goblin(200), new Vec3(-2f, 0f, 0f)));
            var allies = world.EnemyIds.Where(id => id != shaman).ToList();
            Hurt(world, allies[0], 20);
            Hurt(world, allies[1], 120);

            var cast = Next<EnemyCastStarted>(world);
            Assert.That(cast.Caster, Is.EqualTo(shaman));
            Assert.That(cast.Target, Is.EqualTo(allies[1]), "the most hurt");
            Assert.That(cast.LandsAtTick - cast.Tick, Is.EqualTo(72), "1.2 s to read and interrupt it");
            Assert.That(world.GetEnemy(shaman).IsCasting, Is.True, "the telegraph is in the world's state too, for drawing");

            var healed = Next<EnemyHealed>(world);
            Assert.That(healed.Tick, Is.EqualTo(cast.LandsAtTick));
            Assert.That((healed.Target, healed.Amount, healed.Health), Is.EqualTo((allies[1], 50, 130)), "a quarter of its 200");
        }

        [Test]
        public void WithNobodyHurtItStrengthensAnAllySoItHitsHarder()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, new Vec3(0f, 0f, -1.5f));
            world.SpawnEnemy(Shaman(), new Vec3(0f, 0f, 6.5f)); // out of the player's way: 8 m off
            var goblin = world.SpawnEnemy(Goblin(), Vec3.Zero);

            var events = new List<SimulationEvent>();
            var buffed = Next<EnemyBuffed>(world, events);
            Assert.That(buffed.Target, Is.EqualTo(goblin));
            Assert.That(world.GetEnemy(goblin).BuffedAt(world.Tick + 1), Is.True);
            events.AddRange(Step(world, 240));

            var hits = events.OfType<PlayerDamaged>().Where(d => d.Attacker == goblin).ToList();
            var before = hits.Where(h => h.Tick <= buffed.Tick).Select(h => h.Amount).ToList();
            var during = hits.Where(h => h.Tick > buffed.Tick && h.Tick < buffed.UntilTick).Select(h => h.Amount).ToList();
            Assert.That(before, Is.Not.Empty);
            Assert.That(before, Has.All.EqualTo(10), "before");
            Assert.That(during, Is.Not.Empty);
            Assert.That(during, Has.All.EqualTo(13), "30% more while strengthened");
        }

        [Test]
        public void AStrengthenedAllyMovesFaster()
        {
            var world = Camp(out _, (Goblin(speed: 3f), new Vec3(0f, 0f, -2f)));
            var goblin = world.EnemyIds.Last();
            Next<EnemyBuffed>(world);

            var from = world.GetEnemy(goblin).Position;
            Step(world, 30);
            var moved = (world.GetEnemy(goblin).Position - from).Length;

            Assert.That(moved, Is.EqualTo(3f * 1.25f * 0.5f).Within(0.05f), "25% faster for half a second");
        }

        [Test]
        public void AHitDuringTheCastInterruptsIt()
        {
            var world = Camp(out var shaman, (Goblin(), new Vec3(2f, 0f, 0f)));
            Hurt(world, world.EnemyIds.Last(), 50);
            var cast = Next<EnemyCastStarted>(world);
            Step(world, 20);

            world.DamageEnemy(shaman, P, 1);
            var events = Step(world);
            Assert.That(events.OfType<DamageDealt>().Single().InterruptedCast, Is.True, "so it can say so");
            Assert.That(world.GetEnemy(shaman).IsCasting, Is.False);
            events.AddRange(Step(world, cast.LandsAtTick - world.Tick + 10));
            Assert.That(events.OfType<EnemyHealed>(), Is.Empty, "the heal never came");

            var again = Next<EnemyCastStarted>(world);
            Assert.That(again.Tick - cast.Tick, Is.LessThan(72 + 240), "it tries again sooner than a full cooldown after a finished cast");
        }

        [Test]
        public void ItKeepsBackFromTheHunters()
        {
            var world = Camp(out var shaman);
            world.PlacePlayer(P, new Vec3(0f, 0f, -3f));

            Step(world, 60);

            var distance = (world.GetEnemy(shaman).Position - world.GetPlayer(P).Position).Length;
            Assert.That(distance, Is.GreaterThan(5f), "it backed away towards its 6 m");
        }

        [Test]
        public void ACastInProgressSurvivesASnapshotAndLandsTheSame()
        {
            var world = Camp(out var shaman, (Goblin(), new Vec3(2f, 0f, 0f)));
            Hurt(world, world.EnemyIds.Last(), 50);
            Next<EnemyCastStarted>(world);
            Step(world, 10);

            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(copy.GetEnemy(shaman).IsCasting, Is.True, "a guest sees the cast");
            Assert.That(copy.GetEnemy(shaman).CastTargetId, Is.EqualTo(world.GetEnemy(shaman).CastTargetId));
            var original = Step(world, 600).Select(e => e.GetType().Name + e.Tick).ToList();
            var restored = Step(copy, 600).Select(e => e.GetType().Name + e.Tick).ToList();

            Assert.That(restored, Is.EqualTo(original));
            Assert.That(original, Has.Some.StartsWith(nameof(EnemyHealed)));
            Assert.That(original, Has.Some.StartsWith(nameof(EnemyBuffed)), "and the strength after it, too");
            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()));
        }

        [Test]
        public void ASupportCasterIsOnlyThat()
        {
            var shaman = Shaman();
            shaman.Guard = new GuardDefinition();
            var config = Config();
            config.Gates = new[] { new GateDefinition { Id = "g", Name = "g", Rooms = { new RoomDefinition { Width = 10f, Length = 10f, Spawns = { new RoomSpawn(shaman, Vec3.Zero) } } } } };

            Assert.Throws<ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
