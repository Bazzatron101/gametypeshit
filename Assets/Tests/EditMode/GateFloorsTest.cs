using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 117: a gate can be a stack of floors joined by stairs that go both ways, each floor keeping its own state.</summary>
    public class GateFloorsTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        private static readonly EnemyDefinition Dummy = new EnemyDefinition { Name = "Dummy", MaxHealth = 10, MoveSpeed = 0f, AttackDamage = 0, XpReward = 0 };

        /// <summary>Two floors: the first a room with a dummy then a stairs room; the second a checkpoint room with a dummy.</summary>
        private static GateDefinition TwoFloors(int soloRevives = 3)
        {
            var gate = new GateDefinition { Id = "cellar", Name = "Cellar", SoloRevives = soloRevives, WipeDelaySeconds = 1f, StairsRoom = 1, StairsOffset = new Vec3(0f, 0f, 2f) };
            gate.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f, Spawns = { new RoomSpawn(Dummy, new Vec3(3f, 0f, 0f)) }, HasCheckpoint = true, CheckpointOffset = new Vec3(0f, 0f, 3f) });
            gate.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            var lower = new GateDefinition();
            lower.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            lower.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f, Spawns = { new RoomSpawn(Dummy, new Vec3(3f, 0f, 0f)) }, HasCheckpoint = true, CheckpointOffset = new Vec3(0f, 0f, 3f) });
            gate.Floors.Add(lower);
            return gate;
        }

        private static SimulationConfig Config(GateDefinition gate = null) => new SimulationConfig { TickRate = 60, Gates = new[] { gate ?? TwoFloors() } };

        private static SimulationWorld Run(int players = 1, GateDefinition gate = null)
        {
            var world = new SimulationWorld(Config(gate));
            for (var i = 1; i <= players; i++) world.AddPlayer(new PlayerId(i), Vec3.Zero);
            world.StartGate("cellar");
            Step(world);
            return world;
        }

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks = 1)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                // These tests are about the floors, so the party always votes to push on at the stairs (camping is CampTest's).
                var votes = new Dictionary<PlayerId, PlayerCommand>();
                foreach (var id in world.PlayerIds) votes[id] = new PlayerCommand(0f, 0f, action: PlayerAction.CampVote(false));
                world.Step(votes);
                all.AddRange(world.Events);
            }
            return all;
        }

        private static void Everyone(SimulationWorld world, Vec3 at)
        {
            foreach (var id in world.PlayerIds) world.PlacePlayer(id, at);
        }

        private static void KillAll(SimulationWorld world, PlayerId by)
        {
            foreach (var id in world.EnemyIds.ToList()) world.DamageEnemy(id, by, 1000);
        }

        [Test]
        public void ASingleFloorGateIsOneFloorAndHasNoStairs()
        {
            var world = Run(gate: new GateDefinition { Id = "cellar", Name = "Cellar", Rooms = { new RoomDefinition { Width = 10f, Length = 10f } } });
            Assert.That((world.Gate.FloorCount, world.Gate.Floor), Is.EqualTo((1, 0)));
            Assert.That(world.Gate.StairsDown, Is.Null);
            Assert.That(world.Gate.StairsUp, Is.Null);
        }

        [Test]
        public void TheWholePartyGoesDownAndBackUp()
        {
            var world = Run(2);
            var down = world.Gate.StairsDown.Value;
            world.PlacePlayer(A, down);
            Step(world, 3);
            Assert.That(world.Gate.Floor, Is.EqualTo(0), "one hunter alone on the stairs is not enough");

            world.PlacePlayer(B, down);
            var events = Step(world, 2);
            Assert.That(events.OfType<FloorChanged>().Select(e => e.Floor), Is.EqualTo(new[] { 1 }));
            Assert.That(world.Gate.Floor, Is.EqualTo(1));
            var entrance = world.Gate.Layout.Entrance;
            foreach (var id in world.PlayerIds) Assert.That((world.GetPlayer(id).Position - entrance).Length, Is.LessThan(2f), "at the stairs up of the floor below");

            Step(world, 10);
            Assert.That(world.Gate.Floor, Is.EqualTo(1), "arriving on stairs does not send the party back");

            Everyone(world, world.Gate.StairsUp.Value); // step off, then back on
            Step(world, 2);
            Assert.That(world.Gate.Floor, Is.EqualTo(1), "still locked until everyone has left the stairs");
            Everyone(world, world.Gate.Layout.Rooms[1].Centre);
            Step(world, 2);
            Everyone(world, world.Gate.StairsUp.Value);
            Step(world, 2);
            Assert.That(world.Gate.Floor, Is.EqualTo(0));
        }

        [Test]
        public void EachFloorKeepsItsRoomsAndCheckpointsWhileTheyAreAway()
        {
            var world = Run();
            world.PlacePlayer(A, world.Gate.Layout.Rooms[0].Centre);
            Step(world, 2);
            KillAll(world, A);
            Step(world, 3);
            Assert.That(world.Gate.RoomState(0), Is.EqualTo(RoomState.Cleared));
            world.PlacePlayer(A, world.Gate.Layout.Checkpoints[0].Position);
            Step(world, 2);
            Assert.That(world.Gate.IsCheckpointActivated(0), Is.True);

            world.PlacePlayer(A, world.Gate.StairsDown.Value);
            Step(world, 2);
            Assert.That(world.Gate.Floor, Is.EqualTo(1));
            Assert.That(world.Gate.RoomState(0), Is.EqualTo(RoomState.Cleared), "the new floor's first room has nothing in it");
            Assert.That(world.Gate.IsCheckpointActivated(0), Is.False, "a floor's checkpoints are its own");

            Everyone(world, world.Gate.StairsUp.Value);
            Step(world, 2); // locked; step off and on
            Everyone(world, world.Gate.Layout.Rooms[1].Centre);
            Step(world, 2);
            Everyone(world, world.Gate.StairsUp.Value);
            Step(world, 2);

            Assert.That(world.Gate.Floor, Is.EqualTo(0));
            Assert.That(world.Gate.RoomState(0), Is.EqualTo(RoomState.Cleared));
            Assert.That(world.Gate.IsCheckpointActivated(0), Is.True, "as they left it");
            Assert.That(world.EnemyIds.Where(id => !world.GetEnemy(id).IsDefeated), Is.Empty, "nothing of the other floor is in the world");
        }

        private static void GoDown(SimulationWorld world)
        {
            Everyone(world, world.Gate.StairsDown.Value);
            Step(world, 2);
            Assert.That(world.Gate.Floor, Is.EqualTo(1));
        }

        [Test]
        public void AWipeOnTheSecondFloorReturnsThePartyThereNotToTheFirst()
        {
            var world = Run(2);
            GoDown(world);
            world.PlacePlayer(A, world.Gate.Layout.Checkpoints[0].Position);
            Everyone(world, world.Gate.Layout.Checkpoints[0].Position);
            Step(world, 3);
            Assert.That(world.Gate.IsCheckpointActivated(0), Is.True);
            foreach (var id in world.PlayerIds) world.DamagePlayerForTesting(id, 100000);

            var events = Step(world, 200);

            Assert.That(events.OfType<GateWiped>(), Is.Not.Empty);
            Assert.That(world.Gate.Floor, Is.EqualTo(1));
            Assert.That(world.PlayerIds.All(id => !world.GetPlayer(id).IsDefeated), Is.True);
        }

        [Test]
        public void ASoloRestartRefillsOnlyTheFloorTheHunterIsOn()
        {
            var world = Run(gate: TwoFloors(soloRevives: 0));
            world.PlacePlayer(A, world.Gate.Layout.Rooms[0].Centre);
            Step(world, 2);
            KillAll(world, A);
            Step(world, 3);
            Assert.That(world.Gate.RoomState(0), Is.EqualTo(RoomState.Cleared));

            GoDown(world);
            world.PlacePlayer(A, world.Gate.Layout.Rooms[1].Centre);
            Step(world, 2);
            Assert.That(world.Gate.RoomState(1), Is.EqualTo(RoomState.Entered));
            world.DamagePlayerForTesting(A, 100000);
            Step(world, 2);

            var events = Step(world, 5, respawn: true);

            Assert.That(events.OfType<GateRestarted>(), Is.Not.Empty);
            Assert.That(world.Gate.Floor, Is.EqualTo(1), "back at this floor's entrance");
            Assert.That(world.Gate.RoomState(1), Is.EqualTo(RoomState.NotEntered), "this floor refilled");
            Everyone(world, world.Gate.StairsUp.Value);
            Step(world, 2);
            Everyone(world, world.Gate.Layout.Rooms[1].Centre);
            Step(world, 2);
            Everyone(world, world.Gate.StairsUp.Value);
            Step(world, 2);
            Assert.That(world.Gate.Floor, Is.EqualTo(0));
            Assert.That(world.Gate.RoomState(0), Is.EqualTo(RoomState.Cleared), "the other floor stayed as it was");
        }

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks, bool respawn)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [A] = new PlayerCommand(0f, 0f, respawn: respawn) });
                all.AddRange(world.Events);
            }
            return all;
        }

        [Test]
        public void AJoinerAppearsOnThePartysFloorAndSnapshotsCarryEveryFloor()
        {
            var world = Run(2);
            world.PlacePlayer(A, world.Gate.Layout.Rooms[0].Centre);
            Step(world, 2);
            KillAll(world, A);
            Step(world, 3);
            GoDown(world);

            var joiner = world.JoinPosition(new PlayerId(3));
            Assert.That(joiner, Is.Not.Null);
            Assert.That((joiner.Value - world.Gate.LatestCheckpointPosition).Length, Is.LessThan(1.5f), "at this floor's latest checkpoint, its entrance so far");
            Assert.That(world.Gate.Layout.Rooms.Any(r => r.Contains(joiner.Value)), Is.True, "on the second floor's ground");

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(guest.Gate.Floor, Is.EqualTo(1));
            Assert.That(guest.Gate.FloorCount, Is.EqualTo(2));
            Everyone(guest, guest.Gate.StairsUp.Value);
        }

        [Test]
        public void TheGateIsOnlyClearedOnTheLastFloor()
        {
            var world = Run();
            world.PlacePlayer(A, world.Gate.Layout.Rooms[0].Centre);
            Step(world, 2);
            KillAll(world, A);
            Step(world, 5);
            Assert.That(world.Gate.IsCleared, Is.False, "the first floor alone does not clear it");

            GoDown(world);
            world.PlacePlayer(A, world.Gate.Layout.Rooms[1].Centre);
            Step(world, 2);
            KillAll(world, A);
            Assert.That(Step(world, 5).OfType<GateCleared>().Count(), Is.EqualTo(1));
        }
    }
}
