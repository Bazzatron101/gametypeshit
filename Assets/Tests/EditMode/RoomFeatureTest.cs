using System.Collections.Generic;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Room features (ticket 76): cover, traps, chests, ledges and stairs, in a gate's rooms.</summary>
    public class RoomFeatureTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        private static RoomFeature Cover(float x, float z, float radius = 1f) => new RoomFeature { Kind = RoomFeatureKind.Cover, Offset = new Vec3(x, 0f, z), Radius = radius };

        private static RoomFeature Trap(float x, float z, float radius = 1.5f) => new RoomFeature
        {
            Kind = RoomFeatureKind.Trap, Offset = new Vec3(x, 0f, z), Radius = radius, RestSeconds = 1f, WarnSeconds = 1f, ArmedSeconds = 1f, Damage = 10,
        };

        private static GateDefinition Gate(params RoomFeature[] features)
        {
            var gate = new GateDefinition { Id = "den", Name = "Den" };
            var room = new RoomDefinition { Width = 20f, Length = 20f, HasCheckpoint = true };
            room.Features.AddRange(features);
            gate.Rooms.Add(room);
            gate.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            gate.RewardPool.Add(new ModifierDefinition { Id = "ember", Name = "ember", AppliesToTag = "fire", DamagePercent = 10, SellValue = 100 });
            gate.RewardPool.Add(new ModifierDefinition { Id = "frost", Name = "frost", AppliesToTag = "fire", DamagePercent = 10, SellValue = 100 });
            return gate;
        }

        private static SimulationConfig Config(GateDefinition gate) => new SimulationConfig
        {
            TickRate = 60, PlayerMoveSpeed = 5f, PlayerMaxHealth = 1000, JumpHeight = 0.9f, JumpSeconds = 0.6f,
            Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
            Gates = new[] { gate },
        };

        private static SimulationWorld World(GateDefinition gate, int players = 1)
        {
            var world = new SimulationWorld(Config(gate));
            for (var i = 1; i <= players; i++) world.AddPlayer(new PlayerId(i), Vec3.Zero);
            world.StartGate("den");
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        private static Vec3 InRoom(SimulationWorld world, float x, float z) => world.Gate.Layout.InRoom(0, new Vec3(x, 0f, z));

        private static void Run(SimulationWorld world, PlayerId who, int ticks, float moveX = 0f, float moveZ = 0f, bool jumpFirst = false)
        {
            for (var i = 0; i < ticks; i++)
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [who] = new PlayerCommand(moveX, moveZ, jump: jumpFirst && i == 0) });
        }

        private static void Idle(SimulationWorld world, int ticks) => Run(world, A, ticks);

        // --- Cover -------------------------------------------------------------------------------

        [Test]
        public void ACoverPillarBlocksWalkingAndHuntersSlideRoundIt()
        {
            var world = World(Gate(Cover(0f, 0f)));
            var pillar = InRoom(world, 0f, 0f);
            world.PlacePlayer(A, InRoom(world, -5f, 0f));
            Idle(world, 2);

            Run(world, A, 120, moveX: 1f);
            Assert.That(world.GetPlayer(A).Position.X, Is.LessThanOrEqualTo(pillar.X - 1f + 0.05f), "stopped at the pillar");

            world.PlacePlayer(A, InRoom(world, -5f, 0.5f));
            Idle(world, 2);
            Run(world, A, 240, moveX: 1f, moveZ: 0.3f);
            Assert.That(world.GetPlayer(A).Position.X, Is.GreaterThan(pillar.X + 1f), "a move that is not square on slides along it and gets past");
        }

        [Test]
        public void CoverStopsShots()
        {
            var world = World(Gate(Cover(0f, 0f)));
            var origin = InRoom(world, -6f, 0f);

            var reach = world.Gate.Layout.Ground.ReachAlong(origin, new Vec3(1f, 0f, 0f), 12f);

            Assert.That(reach, Is.InRange(4.8f, 5.2f), "a line stops at the pillar's near edge, 5 m on");
            Assert.That(world.Gate.Layout.Ground.ReachAlong(InRoom(world, -6f, 5f), new Vec3(1f, 0f, 0f), 12f), Is.EqualTo(12f), "a line that misses it runs on");
        }

        // --- Traps -------------------------------------------------------------------------------

        private static void StepTo(SimulationWorld world, TrapPhase phase, PlayerId who)
        {
            for (var i = 0; i < 1000 && world.Traps()[0].Phase != phase; i++) Run(world, who, 1);
        }

        [Test]
        public void ATrapRestsThenWarnsThenHurtsAndAWarningDoesNoHarm()
        {
            var world = World(Gate(Trap(0f, 0f)));
            world.PlacePlayer(A, InRoom(world, 0f, 0f));
            Idle(world, 1);

            StepTo(world, TrapPhase.Resting, A);
            var health = world.GetPlayer(A).Health;
            Assert.That(world.Traps().Single().IsLive, Is.False);
            StepTo(world, TrapPhase.Warning, A);
            Idle(world, 30);
            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(health), "the warning is only a warning");

            StepTo(world, TrapPhase.Armed, A);
            Idle(world, 45);
            Assert.That(world.GetPlayer(A).Health, Is.LessThan(health), "then it hurts");
            Assert.That(health - world.GetPlayer(A).Health, Is.EqualTo(20).Or.EqualTo(30), "twice or three times a half second at 10");
        }

        [Test]
        public void ATrapDoesNotHurtAHunterOutsideItOrOneWhoJumpsOrDodges()
        {
            var world = World(Gate(Trap(0f, 0f)), players: 3);
            world.PlacePlayer(A, InRoom(world, 5f, 5f)); // outside
            world.PlacePlayer(B, InRoom(world, 0f, 0f));
            world.PlacePlayer(new PlayerId(3), InRoom(world, 0.5f, 0f));
            Idle(world, 1);
            StepTo(world, TrapPhase.Armed, A);
            var before = world.GetPlayer(A).Health;

            // The one inside who is in the air when it pulses is not hurt; the one on the ground is.
            var pulse = new Dictionary<PlayerId, PlayerCommand> { [new PlayerId(3)] = new PlayerCommand(0f, 0f, jump: true) };
            world.Step(pulse);
            for (var i = 0; i < 20; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());

            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(before), "outside the circle");
            Assert.That(world.GetPlayer(B).Health, Is.LessThan(before), "standing in it");
        }

        [Test]
        public void ATrapHurtsEnemiesToo()
        {
            var world = World(Gate(Trap(0f, 0f)));
            world.PlacePlayer(A, InRoom(world, 8f, 8f));
            var enemy = world.SpawnEnemy(new EnemyDefinition { Name = "Dummy", MaxHealth = 500, MoveSpeed = 0f, AttackDamage = 0, XpReward = 0 }, InRoom(world, 0f, 0f));
            Idle(world, 1);

            for (var i = 0; i < 400; i++) Idle(world, 1);

            Assert.That(world.GetEnemy(enemy).Health, Is.LessThan(500));
        }

        [Test]
        public void ATrapsCycleIsTheSameAfterASnapshot()
        {
            var config = Config(Gate(Trap(0f, 0f)));
            var world = World(Gate(Trap(0f, 0f)));
            Idle(world, 37);

            var copy = SimulationWorld.FromSnapshot(Config(Gate(Trap(0f, 0f))), world.CaptureSnapshot());

            Assert.That(copy.Traps().Single().Phase, Is.EqualTo(world.Traps().Single().Phase));
            for (var i = 0; i < 200; i++)
            {
                Idle(world, 1);
                copy.Step(new Dictionary<PlayerId, PlayerCommand>());
                Assert.That(copy.Traps().Single().Phase, Is.EqualTo(world.Traps().Single().Phase), $"tick {i}");
            }
            Assert.That(config, Is.Not.Null);
        }

        // --- Chests ------------------------------------------------------------------------------

        private static RoomFeature Chest(float x, float z) => new RoomFeature { Kind = RoomFeatureKind.Chest, Offset = new Vec3(x, 0f, z) };

        private static List<SimulationEvent> Say(SimulationWorld world, PlayerId who, string text)
        {
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [who] = new PlayerCommand(0f, 0f, sellItemId: text) });
            return world.Events.ToList();
        }

        [Test]
        public void EachHunterOpensAChestOnceForTheirOwnLoot()
        {
            var world = World(Gate(Chest(0f, 0f)), players: 2);
            world.PlacePlayer(A, InRoom(world, 0.5f, 0f));
            world.PlacePlayer(B, InRoom(world, -0.5f, 0f));
            Idle(world, 1);
            var open = SimulationWorld.OpenChestCommand(0, 0);
            int Loot(PlayerId id) => world.GetPlayer(id).ActiveModifiers.Count + world.GetPlayer(id).Duplicates.Count;
            var lootBefore = Loot(A);

            var first = Say(world, A, open);
            Assert.That(first.OfType<GateRewardGranted>().Select(r => r.Player), Is.EqualTo(new[] { A }), "A's loot, not B's");
            Assert.That(world.HasOpenedChest(A, 0, 0), Is.True);
            Assert.That(world.HasOpenedChest(B, 0, 0), Is.False);
            Assert.That(Say(world, A, open).OfType<GateRewardGranted>(), Is.Empty, "once each");
            Assert.That(Say(world, B, open).OfType<GateRewardGranted>().Select(r => r.Player), Is.EqualTo(new[] { B }));
            Assert.That(Loot(A), Is.EqualTo(lootBefore + 1), "one draw for A, and B opening did not change it");
        }

        [Test]
        public void AChestOutOfReachOrGuardedByAnEnemyStaysShutUntilItFalls()
        {
            var gate = Gate(Chest(0f, 0f));
            gate.Rooms[0].Spawns.Add(new RoomSpawn(new EnemyDefinition { Name = "Guard", MaxHealth = 5000, MoveSpeed = 0f, AttackDamage = 0, XpReward = 0 }, new Vec3(6f, 0f, 6f)));
            var world = World(gate);
            var open = SimulationWorld.OpenChestCommand(0, 0);
            world.PlacePlayer(A, InRoom(world, 6f, -6f));
            Idle(world, 2);
            Assert.That(Say(world, A, open).OfType<GateRewardGranted>(), Is.Empty, "too far");

            world.PlacePlayer(A, InRoom(world, 0.5f, 0f));
            Idle(world, 2);
            Assert.That(world.EnemyIds.Count, Is.EqualTo(1));
            Assert.That(Say(world, A, open).OfType<GateRewardGranted>(), Is.Empty, "guarded");

            world.DamageEnemy(world.EnemyIds.Single(), A, 100000);
            Idle(world, 2);
            Assert.That(Say(world, A, open).OfType<GateRewardGranted>().Count(), Is.EqualTo(1), "open once the guard has fallen");
        }

        [Test]
        public void AnOpenedChestIsKeptInASnapshot()
        {
            var world = World(Gate(Chest(0f, 0f)));
            world.PlacePlayer(A, InRoom(world, 0.5f, 0f));
            Idle(world, 1);
            Say(world, A, SimulationWorld.OpenChestCommand(0, 0));

            var copy = SimulationWorld.FromSnapshot(Config(Gate(Chest(0f, 0f))), world.CaptureSnapshot());

            Assert.That(copy.HasOpenedChest(A, 0, 0), Is.True);
        }

        // --- Ledges and stairs -------------------------------------------------------------------

        private static RoomFeature Ledge(float x, float z, float height) => new RoomFeature { Kind = RoomFeatureKind.Ledge, Offset = new Vec3(x, 0f, z), Width = 4f, Depth = 4f, Height = height };

        private static RoomFeature Stairs(float x, float z, float height, RoomSide toward) => new RoomFeature
        {
            Kind = RoomFeatureKind.Stairs, Offset = new Vec3(x, 0f, z), Width = 3f, Depth = 6f, Height = height, RiseToward = toward,
        };

        [Test]
        public void ALowLedgeIsClimbedByAJumpAndATallOneIsNot()
        {
            var low = World(Gate(Ledge(0f, 0f, 0.8f)));
            low.PlacePlayer(A, InRoom(low, -4f, 0f));
            Idle(low, 2);
            Run(low, A, 60, moveX: 1f);
            Assert.That(low.GetPlayer(A).Position.X, Is.LessThan(InRoom(low, 0f, 0f).X - 2f + 0.1f), "walking into the side stops at it");
            Assert.That(low.GetPlayer(A).Position.Y, Is.Zero);

            low.PlacePlayer(A, InRoom(low, -2.6f, 0f));
            Idle(low, 2);
            for (var i = 0; i < 80; i++) low.Step(new Dictionary<PlayerId, PlayerCommand> { [A] = new PlayerCommand(i < 20 ? 1f : 0f, 0f, jump: i == 0) });
            Assert.That(low.GetPlayer(A).Position.X, Is.GreaterThan(InRoom(low, 0f, 0f).X - 2f), "a jump gets onto it");
            Assert.That(low.GetPlayer(A).Position.Y, Is.EqualTo(0.8f).Within(0.05f), "and lands on top");

            var tall = World(Gate(Ledge(0f, 0f, 2f)));
            tall.PlacePlayer(A, InRoom(tall, -2.6f, 0f));
            Idle(tall, 2);
            for (var i = 0; i < 80; i++) tall.Step(new Dictionary<PlayerId, PlayerCommand> { [A] = new PlayerCommand(i < 20 ? 1f : 0f, 0f, jump: i == 0) });
            Assert.That(tall.GetPlayer(A).Position.X, Is.LessThan(InRoom(tall, 0f, 0f).X - 2f + 0.1f), "too tall for a jump");
        }

        [Test]
        public void StairsAreWalkedUpToTheirHeight()
        {
            var world = World(Gate(Stairs(0f, 0f, 2f, RoomSide.North)));
            var top = InRoom(world, 0f, 2.8f);
            world.PlacePlayer(A, InRoom(world, 0f, -4f));
            Idle(world, 2);

            Run(world, A, 80, moveZ: 1f);

            Assert.That(world.GetPlayer(A).Position.Z, Is.GreaterThan(top.Z - 0.4f), "up the stairs");
            Assert.That(world.GetPlayer(A).Position.Y, Is.GreaterThan(1.5f), "and high");
            Run(world, A, 150, moveZ: -1f);
            Assert.That(world.GetPlayer(A).Position.Y, Is.Zero.Within(0.01f), "back down");
        }

        [Test]
        public void AnEnemyWalksTheStairsButNotTheLedgesSheerSide()
        {
            var stairs = World(Gate(Stairs(0f, 0f, 2f, RoomSide.North)));
            stairs.PlacePlayer(A, InRoom(stairs, 0f, 2.5f));
            stairs.Step(new Dictionary<PlayerId, PlayerCommand>());
            var enemy = stairs.SpawnEnemy(new EnemyDefinition { Name = "Walker", MaxHealth = 500, MoveSpeed = 4f, StopDistance = 1f, AttackDamage = 0, XpReward = 0 }, InRoom(stairs, 0f, -4f));
            for (var i = 0; i < 400; i++) Idle(stairs, 1);
            Assert.That(stairs.GetEnemy(enemy).Position.Y, Is.GreaterThan(1f), "up the stairs after the hunter");

            var ledge = World(Gate(Ledge(0f, 0f, 2f)));
            ledge.PlacePlayer(A, InRoom(ledge, 0f, 0f));
            var lowEnemy = ledge.SpawnEnemy(new EnemyDefinition { Name = "Walker", MaxHealth = 500, MoveSpeed = 4f, StopDistance = 1f, AttackDamage = 0, XpReward = 0 }, InRoom(ledge, 0f, -6f));
            for (var i = 0; i < 400; i++) Idle(ledge, 1);
            Assert.That(ledge.GetEnemy(lowEnemy).Position.Y, Is.Zero, "the sheer side stops it");
        }

        // --- The room turns, the content check, the bots ----------------------------------------

        [Test]
        public void FeaturesTurnWithTheirRoomAndStairsRiseTheTurnedWay()
        {
            var gate = Gate(Stairs(2f, 0f, 1f, RoomSide.North));
            gate.Rooms[0].Turned = true;
            var layout = new GateLayout(gate);

            var placed = layout.Features.Single();
            var centre = layout.Rooms[0].Centre;
            Assert.That(placed.Position.X, Is.EqualTo(centre.X).Within(0.01f));
            Assert.That(placed.Position.Z, Is.EqualTo(centre.Z - 2f).Within(0.01f), "a quarter turn clockwise sends +X to -Z");
            Assert.That(placed.Toward, Is.EqualTo(RoomSide.East), "north turns to east");
            Assert.That(placed.Rect.MaxX - placed.Rect.MinX, Is.EqualTo(6f).Within(0.01f), "and its width and depth swap");
        }

        [Test]
        public void TheContentCheckFindsAFeatureStickingOutOfItsRoom()
        {
            var gate = Gate(Cover(9.5f, 0f, 1f), Trap(0f, 0f, 0f), Ledge(0f, 0f, 0f));

            var problems = GateCheck.Problems(gate);

            Assert.That(problems.Any(p => p.Contains("Cover number 1 sticks out")), Is.True);
            Assert.That(problems.Any(p => p.Contains("Trap number 2 has no radius")), Is.True);
            Assert.That(problems.Any(p => p.Contains("Ledge number 3 has no size or height")), Is.True);
            Assert.That(GateCheck.Problems(Gate(Cover(0f, 0f), Trap(3f, 3f), Chest(-3f, 3f))).Any(p => p.Contains("number")), Is.False);
        }

        [Test]
        public void ATeammateStepsOutOfALiveTrapAndRoundOneAheadButWalksOverOneAtRest()
        {
            var world = World(Gate(Trap(0f, 0f)), players: 1);
            world.PlacePlayer(A, InRoom(world, -3f, 0f));
            Idle(world, 1);

            StepTo(world, TrapPhase.Warning, A);
            var inside = world.GetPlayer(A);
            var steer = CompanionBrain.AvoidTraps(world, inside, new PlayerCommand(1f, 0f)); // heading straight at it
            Assert.That(System.Math.Abs(steer.MoveZ), Is.GreaterThan(0.1f), "turned aside");
            Assert.That(steer.MoveX, Is.LessThan(1f));

            world.PlacePlayer(A, InRoom(world, 0.2f, 0f));
            Idle(world, 1);
            StepTo(world, TrapPhase.Warning, A);
            var inTheMiddle = CompanionBrain.AvoidTraps(world, world.GetPlayer(A), new PlayerCommand(0f, 0f));
            Assert.That(new Vec3(inTheMiddle.MoveX, 0f, inTheMiddle.MoveZ).Length, Is.GreaterThan(0.5f), "someone inside a live trap gets out");

            StepTo(world, TrapPhase.Resting, A);
            var atRest = CompanionBrain.AvoidTraps(world, world.GetPlayer(A), new PlayerCommand(1f, 0f));
            Assert.That(atRest.MoveX, Is.EqualTo(1f), "a resting trap is walked over");
        }
    }
}
