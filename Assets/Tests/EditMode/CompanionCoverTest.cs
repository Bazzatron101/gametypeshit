using System.Collections.Generic;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Bot teammates plan a way round cover (ticket 159): a wall of pillars no longer holds one back from its leader.</summary>
    public class CompanionCoverTest
    {
        private static readonly PlayerId Leader = new PlayerId(1);
        private static readonly PlayerId Bot = new PlayerId(2);

        private static RoomFeature Cover(float x, float z, float radius) => new RoomFeature { Kind = RoomFeatureKind.Cover, Offset = new Vec3(x, 0f, z), Radius = radius };

        private static SimulationWorld World(params RoomFeature[] features)
        {
            var gate = new GateDefinition { Id = "den", Name = "Den" };
            var room = new RoomDefinition { Width = 30f, Length = 20f, HasCheckpoint = true };
            room.Features.AddRange(features);
            gate.Rooms.Add(room);
            gate.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            gate.RewardPool.Add(new ModifierDefinition { Id = "ember", Name = "ember", AppliesToTag = "fire", DamagePercent = 10, SellValue = 100 });
            gate.RewardPool.Add(new ModifierDefinition { Id = "frost", Name = "frost", AppliesToTag = "fire", DamagePercent = 10, SellValue = 100 });
            var world = new SimulationWorld(new SimulationConfig
            {
                TickRate = 60, PlayerMoveSpeed = 5f, PlayerMaxHealth = 1000,
                Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
                Gates = new[] { gate },
            });
            world.AddPlayer(Leader, Vec3.Zero);
            world.AddPlayer(Bot, Vec3.Zero);
            world.StartGate("den");
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        /// <summary>A wall of overlapping pillars across the middle of the room, x from -9 to 9.</summary>
        private static RoomFeature[] Wall() => Enumerable.Range(-9, 19).Select(x => Cover(x, 0f, 1.2f)).ToArray();

        private static Vec3 At(SimulationWorld world, float x, float z) => world.Gate.Layout.InRoom(0, new Vec3(x, 0f, z));

        [Test]
        public void AClearLineGoesStraightAndABlockedOneIsPlannedRound()
        {
            var world = World(Wall());
            var layout = world.Gate.Layout;
            var side = At(world, -12f, -6f);
            var sameSide = At(world, -12f, 6f);
            Assert.That(layout.NextWaypoint(side, sameSide), Is.EqualTo(sameSide), "clear of the wall: straight");

            var behind = At(world, 0f, -6f);
            var far = At(world, 0f, 6f);
            var way = layout.NextWaypoint(behind, far);
            Assert.That(way, Is.Not.EqualTo(far), "the wall is in the way: head for a corner of a way round");
            Assert.That(GroundPath.IsClear(layout.Ground, behind, way), "and that corner is in plain sight");
            Assert.That(layout.NextWaypoint(behind, far), Is.EqualTo(way), "the same plan every time");
        }

        [Test]
        public void ABotBehindAWideWallReachesItsLeaderOnTheFarSide()
        {
            var world = World(Wall());
            world.PlacePlayer(Leader, At(world, 0f, 6f));
            world.PlacePlayer(Bot, At(world, 0f, -6f));
            var brain = new CompanionBrain(new CompanionRecord(), seed: 5) { Leader = Leader };
            var closest = float.MaxValue;
            for (var tick = 0; tick < 60 * 25; tick++)
            {
                var commands = new Dictionary<PlayerId, PlayerCommand> { [Bot] = brain.Next(world, Bot, world.Events) };
                world.Step(commands);
                var d = (world.GetPlayer(Bot).Position - world.GetPlayer(Leader).Position).Length;
                closest = System.Math.Min(closest, d);
            }
            var end = world.GetPlayer(Bot).Position;
            Assert.That(end.Z, Is.GreaterThan(world.GetPlayer(Leader).Position.Z - 4f), "it is on the leader's side of the wall (z 10 is the wall)");
            Assert.That(closest, Is.LessThan(5f), "and in formation beside its leader (its spot is a few metres from them)");
        }

        [Test]
        public void TenBotsPlanningRoundCoverStayCheap()
        {
            var world = World(Wall());
            var layout = world.Gate.Layout;
            var from = At(world, 0f, -6f);
            var to = At(world, 0f, 6f);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < 10 * 60; i++) layout.NextWaypoint(from, to); // ten bots, a second of ticks, the worst case: all planning every tick
            Assert.That(clock.ElapsedMilliseconds, Is.LessThan(4000));
        }
    }
}
