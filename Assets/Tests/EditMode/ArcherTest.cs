using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The goblin archer (ticket 64), the first enemy that fights from range. It walks in to its preferred distance
    /// and no closer, backs away from anyone too close while it reloads, and shoots: a telegraphed windup aimed
    /// where its target stood, then a shot that flies along that line. A sidestep, a dodge or a jump avoids it; it
    /// hits summons in its way too. Shots in flight are in snapshots.
    /// </summary>
    public class ArcherTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static EnemyDefinition Archer() => new EnemyDefinition
        {
            Name = "Goblin Archer", MaxHealth = 1000, MoveSpeed = 3f, StopDistance = 1.2f, XpReward = 0,
            AttackDamage = 12, AttackRange = 10f, AttackWindupSeconds = 0.5f, AttackCooldownSeconds = 1.5f,
            Ranged = new RangedAttackDefinition { PreferredDistance = 7f, RetreatDistance = 4f, ShotSpeed = 14f, ShotRange = 14f, ShotRadius = 0.4f, JumpClearance = 0.5f },
        };

        private static SimulationConfig Config(params SkillDefinition[] skills) => new SimulationConfig
        { KnowEverySkillAtStart = true,
            TickRate = 60, PlayerMoveSpeed = 5f, PlayerMaxHealth = 1000, Skills = skills,
        };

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

        private static SimulationWorld Range(out EnemyId archer, float distance = 8f)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, Vec3.Zero);
            archer = world.SpawnEnemy(Archer(), new Vec3(0f, 0f, distance));
            return world;
        }

        private static float Distance(SimulationWorld world, EnemyId archer)
        {
            var a = world.GetEnemy(archer).Position;
            var p = world.GetPlayer(P).Position;
            return MathF.Sqrt((a.X - p.X) * (a.X - p.X) + (a.Z - p.Z) * (a.Z - p.Z));
        }

        /// <summary>Steps until the archer starts drawing on the player; returns the announcement.</summary>
        private static EnemyAttackStarted NextDraw(SimulationWorld world)
        {
            for (var i = 0; i < 400; i++)
            {
                var started = Step(world).OfType<EnemyAttackStarted>().FirstOrDefault();
                if (started != null) return started;
            }
            Assert.Fail("the archer never drew");
            return null;
        }

        // --- Keeping its distance ----------------------------------------------------------------

        [Test]
        public void ItWalksInToItsPreferredDistanceAndNoCloser()
        {
            var world = Range(out var archer, distance: 20f);

            Step(world, 400);

            Assert.That(Distance(world, archer), Is.EqualTo(7f).Within(0.2f));
        }

        [Test]
        public void ItBacksAwayFromSomeoneTooCloseWhileItReloads()
        {
            var world = Range(out var archer, distance: 8f);
            var draw = NextDraw(world);
            Step(world, draw.LandsAtTick - world.Tick); // loosed: reloading now

            world.PlacePlayer(P, world.GetEnemy(archer).Position + new Vec3(0f, 0f, -2f));
            Step(world, 30);

            Assert.That(Distance(world, archer), Is.GreaterThan(3f), "it gave ground");
        }

        [Test]
        public void ReadyToShootItShootsEvenAtCloseRange()
        {
            var world = Range(out _, distance: 2f);

            Assert.That(NextDraw(world).Tick, Is.LessThanOrEqualTo(2), "point blank is still a shot");
        }

        // --- The shot ------------------------------------------------------------------------------

        [Test]
        public void TheShotIsTelegraphedThenFliesAndHits()
        {
            var world = Range(out var archer);
            var draw = NextDraw(world);
            var state = world.GetEnemy(archer);
            Assert.That(state.AttackDirection.Z, Is.LessThan(-0.99f), "aimed at the player, for the aim line");
            Assert.That(draw.LandsAtTick - draw.Tick, Is.EqualTo(30), "half a second to see it coming");
            var arrives = world.HitArrivesAtTick(draw);

            Step(world, draw.LandsAtTick - world.Tick);
            Assert.That(world.EnemyShots, Has.Count.EqualTo(1), "loosed");
            var hit = Step(world, 60).OfType<PlayerDamaged>().Single();

            Assert.That(hit.Attacker, Is.EqualTo(archer));
            Assert.That(hit.Amount, Is.EqualTo(12));
            Assert.That(hit.Tick, Is.EqualTo(arrives), "when the bots expect it");
            Assert.That(world.EnemyShots, Is.Empty, "a shot that hits is spent");
        }

        [Test]
        public void ASidestepAvoidsIt()
        {
            var world = Range(out _);
            NextDraw(world);

            world.PlacePlayer(P, new Vec3(2f, 0f, 0f)); // off the line it was aimed along
            var events = Step(world, 90);

            Assert.That(events.OfType<PlayerDamaged>(), Is.Empty);
        }

        [Test]
        public void ADodgeThroughItAvoidsIt()
        {
            var world = Range(out _);
            var draw = NextDraw(world);
            Step(world, world.HitArrivesAtTick(draw) - world.Tick - 3);

            var events = Step(world, 1, new PlayerCommand(0f, 1f, dodge: true)); // into the shot, along its line: only the dodge's invulnerability saves them
            events.AddRange(Step(world, 30));

            Assert.That(events.OfType<PlayerDamaged>(), Is.Empty);
            Assert.That(events.OfType<AttackDodged>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void AJumpOverItAvoidsIt()
        {
            var world = Range(out _);
            var draw = NextDraw(world);
            Step(world, world.HitArrivesAtTick(draw) - world.Tick - 15);

            var events = Step(world, 1, new PlayerCommand(0f, 0f, jump: true));
            events.AddRange(Step(world, 30));

            Assert.That(events.OfType<PlayerDamaged>(), Is.Empty);
            Assert.That(events.OfType<AttackJumped>().Count(), Is.EqualTo(1), "it passed under");
        }

        [Test]
        public void TheShotHitsASummonInItsWay()
        {
            var imp = new SkillDefinition
            {
                Id = "call-imp", Name = "Call Imp", Effect = SkillEffectKind.Summon, Damage = 1, SummonHealth = 400, SummonLifetimeSeconds = 10f,
                SummonAttackRange = 1.5f, SummonAttackSeconds = 0.5f, SummonMoveSpeed = 6f, SummonCount = 1, CooldownSeconds = 0.1f,
                ScalingStat = Stat.Intelligence, Tags = new[] { SkillTags.Summon },
            };
            var world = new SimulationWorld(Config(imp));
            world.AddPlayer(P, Vec3.Zero);
            var archer = world.SpawnEnemy(Archer(), new Vec3(0f, 0f, 9f));

            var events = Step(world, 1, new PlayerCommand(0f, 0f, useSkillSlot: 0));
            events.AddRange(Step(world, 240));

            Assert.That(events.OfType<SummonDamaged>().Any(d => d.Attacker == archer), Is.True);
        }

        // --- Co-op ---------------------------------------------------------------------------------

        [Test]
        public void AShotInFlightSurvivesASnapshotAndLandsTheSame()
        {
            var world = Range(out _);
            var draw = NextDraw(world);
            Step(world, draw.LandsAtTick - world.Tick + 10); // flying
            Assert.That(world.EnemyShots, Has.Count.EqualTo(1));

            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(copy.EnemyShots.Single().Position, Is.EqualTo(world.EnemyShots.Single().Position));
            var original = Step(world, 120).Select(e => e.GetType().Name + e.Tick).ToList();
            var restored = Step(copy, 120).Select(e => e.GetType().Name + e.Tick).ToList();

            Assert.That(restored, Is.EqualTo(original));
            Assert.That(original, Has.Some.StartsWith(nameof(PlayerDamaged)), "the restored shot still hit");
            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()));
        }

        [Test]
        public void ARangedEnemyRidesInSnapshotsWithItsNumbers()
        {
            var world = Range(out var archer);
            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            var ranged = copy.GetEnemy(archer).Definition.Ranged;
            Assert.That(ranged, Is.Not.Null);
            Assert.That((ranged.PreferredDistance, ranged.RetreatDistance, ranged.ShotSpeed, ranged.ShotRange, ranged.ShotRadius, ranged.JumpClearance),
                Is.EqualTo((7f, 4f, 14f, 14f, 0.4f, 0.5f)));
        }

        [Test]
        public void AShotStopsAtAWall()
        {
            var room = new GateDefinition { Id = "g", Name = "g", Rooms = { new RoomDefinition { Width = 10f, Length = 10f } } };
            var config = Config();
            config.Gates = new[] { room };
            var world = new SimulationWorld(config);
            world.AddPlayer(P, Vec3.Zero);
            world.StartGate("g");
            var start = world.GetPlayer(P).Position;
            var archer = world.SpawnEnemy(Archer(), start + new Vec3(0f, 0f, 3f));
            var draw = NextDraw(world);
            world.PlacePlayer(P, start + new Vec3(3f, 0f, 0f)); // out of the way: the shot flies on to the wall
            Step(world, draw.LandsAtTick - world.Tick + 1);
            Assert.That(world.EnemyShots, Has.Count.EqualTo(1));

            Step(world, 30); // 14 m of flight would take a second; the wall is much nearer

            Assert.That(world.EnemyShots, Is.Empty);
        }

        // --- The content check ---------------------------------------------------------------------

        [Test]
        public void ARangedEnemyMustShootFromWhereItLikesToStand()
        {
            var archer = Archer();
            archer.Ranged.PreferredDistance = 12f; // further than it starts shooting from

            var config = Config();
            config.Gates = new[] { new GateDefinition { Id = "g", Name = "g", Rooms = { new RoomDefinition { Width = 10f, Length = 10f, Spawns = { new RoomSpawn(archer, Vec3.Zero) } } } } };

            Assert.Throws<ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
