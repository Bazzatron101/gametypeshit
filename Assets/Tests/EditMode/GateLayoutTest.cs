using System.Collections.Generic;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Gate layouts that turn, branch and loop (ticket 73). A gate with doorways is placed on a grid from its entrance,
    /// each room a wall's thickness (1 m) beyond the side its doorway is in; the doorways are the only ways through.
    /// Side rooms need not be cleared, checkpoints count outwards from the entrance, enemies and bots go round corners,
    /// and the content check catches gates that cannot work. A gate with no doorways is still the straight line of ADR 0006.
    /// </summary>
    public class GateLayoutTest
    {
        private static readonly PlayerId P1 = new PlayerId(1);

        private static EnemyDefinition Dummy(int health = 10) => new EnemyDefinition
        {
            Name = "Dummy", MaxHealth = health, MoveSpeed = 0f, AttackDamage = 0, AttackRange = 0f, XpReward = 0,
        };

        private static EnemyDefinition Chaser => new EnemyDefinition
        {
            Name = "Chaser", MaxHealth = 100000, MoveSpeed = 4f, StopDistance = 1f, AttackDamage = 0, AttackRange = 1.2f,
            AttackWindupSeconds = 0.5f, AttackCooldownSeconds = 1f, XpReward = 0,
        };

        private static EnemyDefinition Boss => new EnemyDefinition
        {
            Name = "Chief", MaxHealth = 10,
            Boss = new BossDefinition { Attacks = { new BossAttackDefinition { Kind = BossAttackKind.Slam, Damage = 1, WindupSeconds = 1f, CooldownSeconds = 2f, Radius = 1f } } },
        };

        private static RoomDefinition Room(string label, float width, float length, bool checkpoint = false, bool turned = false, bool side = false, params RoomSpawn[] spawns)
        {
            var room = new RoomDefinition { Label = label, Width = width, Length = length, HasCheckpoint = checkpoint, Turned = turned, IsSideRoom = side };
            room.Spawns.AddRange(spawns);
            return room;
        }

        private static DoorwayDefinition Door(int from, RoomSide side, int to, float shift = 0f) => new DoorwayDefinition { From = from, Side = side, To = to, Shift = shift };

        /// <summary>
        /// A gate that turns and branches (no boss):
        /// <code>
        ///                     [end 4]
        /// [hall 0]=[passage 1]=[den 2]
        ///                     [nook 3]   (a side room)
        /// </code>
        /// hall x -5..5 z 0..10; passage (turned, 8 by 4) x 6..14 z 3..7; den x 15..27 z -1..11; nook x 18..24 z -8..-2; end x 16..26 z 12..22.
        /// <paramref name="endSpawns"/> wait in the end room.
        /// </summary>
        private static GateDefinition Turning(params RoomSpawn[] endSpawns) => new GateDefinition
        {
            Id = "turning", Name = "Turning",
            Rooms =
            {
                Room("hall", 10f, 10f),
                Room("passage", 4f, 8f, turned: true),
                Room("den", 12f, 12f, checkpoint: true),
                Room("nook", 6f, 6f, side: true, spawns: new RoomSpawn(Dummy(), Vec3.Zero)),
                Room("end", 10f, 10f, checkpoint: true, spawns: endSpawns),
            },
            Doorways = { Door(0, RoomSide.East, 1), Door(1, RoomSide.East, 2), Door(2, RoomSide.South, 3), Door(2, RoomSide.North, 4) },
        };

        /// <summary>
        /// A loop of four rooms: a (entrance) and c side by side, b and d above them. a opens north to b and east to c; b and
        /// c both open onto d. a x -5..5 z 0..10; b x -5..5 z 11..21; c x 6..16 z 0..10; d x 6..16 z 11..21.
        /// </summary>
        private static GateDefinition Loop() => new GateDefinition
        {
            Id = "loop", Name = "Loop",
            Rooms = { Room("a", 10f, 10f), Room("b", 10f, 10f, checkpoint: true), Room("c", 10f, 10f), Room("d", 10f, 10f, checkpoint: true) },
            Doorways = { Door(0, RoomSide.North, 1), Door(0, RoomSide.East, 2), Door(1, RoomSide.East, 3), Door(2, RoomSide.North, 3) },
        };

        private static SimulationWorld World(GateDefinition gate)
        {
            var world = new SimulationWorld(new SimulationConfig
            {
                TickRate = 60,
                PlayerMoveSpeed = 5f,
                Progression = new ProgressionDefinition
                {
                    LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10,
                },
                Gates = new[] { gate },
            });
            world.AddPlayer(P1, Vec3.Zero);
            world.StartGate(gate.Id);
            return world;
        }

        private static void Step(SimulationWorld world, int ticks = 1, PlayerCommand? command = null)
        {
            for (var i = 0; i < ticks; i++)
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [P1] = command ?? PlayerCommand.None });
        }

        private static (float, float, float, float) Box(RoomRect r) => (r.MinX, r.MaxX, r.MinZ, r.MaxZ);

        // --- Placement ---------------------------------------------------------------------------

        [Test]
        public void RoomsArePlacedOneWallBeyondTheirDoorways()
        {
            var layout = new GateLayout(Turning());

            Assert.That(layout.IsStraightLine, Is.False);
            Assert.That(layout.Rooms.Select(Box), Is.EqualTo(new[]
            {
                (-5f, 5f, 0f, 10f), // the entrance, at the origin facing +Z
                (6f, 14f, 3f, 7f), // east, turned: 8 long east-west, 4 across
                (15f, 27f, -1f, 11f), // east again
                (18f, 24f, -8f, -2f), // a side room off the den's south side
                (16f, 26f, 12f, 22f), // the way on, north
            }));
            Assert.That(Box(layout.Doorways[0].Floor), Is.EqualTo((5f, 6f, 3.5f, 6.5f)), "a 3 m way across the 1 m wall, centred on the wall the rooms share");
            Assert.That(layout.Entrance, Is.EqualTo(new Vec3(0f, 0f, 2f)));
        }

        [Test]
        public void AShiftMovesTheNextRoomAlongTheSide()
        {
            var gate = new GateDefinition
            {
                Id = "shifted", Name = "Shifted",
                Rooms = { Room("a", 10f, 10f, checkpoint: true), Room("b", 6f, 6f) },
                Doorways = { Door(0, RoomSide.North, 1, shift: 2f) },
            };

            var layout = new GateLayout(gate);

            Assert.That(Box(layout.Rooms[1]), Is.EqualTo((-1f, 5f, 11f, 17f)));
            Assert.That(Box(layout.Doorways[0].Floor), Is.EqualTo((0.5f, 3.5f, 10f, 11f)), "centred on the 6 m the rooms share");
        }

        [Test]
        public void ATurnedRoomTurnsWhatIsPlacedInIt()
        {
            var den = new GateDefinition
            {
                Id = "turned", Name = "Turned",
                Rooms = { Room("hall", 10f, 10f), Room("long", 6f, 20f, checkpoint: true, turned: true, spawns: new RoomSpawn(Dummy(), new Vec3(0f, 0f, 8f))) },
                Doorways = { Door(0, RoomSide.East, 1) },
            };
            den.Rooms[1].CheckpointOffset = new Vec3(2f, 0f, 0f);
            var world = World(den);
            var layout = world.Gate.Layout;
            Assert.That(Box(layout.Rooms[1]), Is.EqualTo((6f, 26f, 2f, 8f)), "20 m east-west, 6 m across");

            Assert.That(layout.Checkpoints.Single().Position, Is.EqualTo(new Vec3(16f, 0f, 3f)), "2 m east of the centre, turned, is 2 m south");
            world.PlacePlayer(P1, new Vec3(10f, 0f, 5f));
            Step(world);
            var spawned = world.GetEnemy(world.EnemyIds.Single()).Position;
            Assert.That((spawned.X, spawned.Z), Is.EqualTo((24f, 5f)), "8 m further in, turned, is 8 m east");
        }

        [Test]
        public void ALoopClosesOnTheRoomsAlreadyPlaced()
        {
            var layout = new GateLayout(Loop());

            Assert.That(GateLayout.Problems(Loop()), Is.Empty);
            Assert.That(layout.Rooms.Select(Box), Is.EqualTo(new[] { (-5f, 5f, 0f, 10f), (-5f, 5f, 11f, 21f), (6f, 16f, 0f, 10f), (6f, 16f, 11f, 21f) }));
            Assert.That(layout.Doorways.Count, Is.EqualTo(4), "both ways into d are open");
            Assert.That(layout.DoorwayCount(3), Is.EqualTo(2));
        }

        [Test]
        public void AGateWithNoDoorwaysIsStillAStraightLine()
        {
            var gate = new GateDefinition { Id = "line", Name = "Line", Rooms = { Room("a", 10f, 10f), Room("b", 4f, 8f), Room("c", 14f, 18f, checkpoint: true) } };

            var layout = new GateLayout(gate);

            Assert.That(layout.IsStraightLine, Is.True);
            Assert.That(layout.Rooms.Select(Box), Is.EqualTo(new[] { (-5f, 5f, 0f, 10f), (-2f, 2f, 10f, 18f), (-7f, 7f, 18f, 36f) }));
            Assert.That(layout.Doorways.Select(d => Box(d.Floor)), Is.EqualTo(new[] { (-2f, 2f, 10f, 10f), (-2f, 2f, 18f, 18f) }), "each room opens onto the next where they overlap");
            var far = new Vec3(5f, 0f, 30f);
            Assert.That(layout.NextWaypoint(new Vec3(4f, 0f, 2f), far), Is.EqualTo(far), "straight there, sliding on the walls, as before");
        }

        [Test]
        public void TheLayoutIsTheSameEveryTime()
        {
            var a = new GateLayout(Turning());
            var b = new GateLayout(Turning());
            Assert.That(b.Rooms.Select(Box), Is.EqualTo(a.Rooms.Select(Box)));
            Assert.That(b.Doorways.Select(d => Box(d.Floor)), Is.EqualTo(a.Doorways.Select(d => Box(d.Floor))));
            Assert.That(b.Checkpoints.Select(c => c.Position), Is.EqualTo(a.Checkpoints.Select(c => c.Position)));
        }

        // --- Walls and doorways ------------------------------------------------------------------

        [Test]
        public void WallsHoldExceptAtADoorway()
        {
            var world = World(Turning());
            var east = new PlayerCommand(1f, 0f);

            world.PlacePlayer(P1, new Vec3(4f, 0f, 1.5f)); // beside the doorway, not in line with it
            Step(world, 60, east);
            Assert.That(world.GetPlayer(P1).Position.X, Is.EqualTo(5f).Within(0.01f), "the wall between hall and passage");

            world.PlacePlayer(P1, new Vec3(4f, 0f, 5f)); // in line with it
            Step(world, 60, east);
            Assert.That(world.GetPlayer(P1).Position.X, Is.GreaterThan(6f), "through the doorway into the passage");
        }

        [Test]
        public void RoomsThatAreNeighboursButNotJoinedKeepTheirWall()
        {
            // In the loop, a and c are joined only by the doorway at z 3.5 to 6.5. From c, walking west at z 9 meets the wall.
            var world = World(Loop());
            world.PlacePlayer(P1, new Vec3(7f, 0f, 9f));
            Step(world, 60, new PlayerCommand(-1f, 0f));
            Assert.That(world.GetPlayer(P1).Position.X, Is.EqualTo(6f).Within(0.01f));
        }

        // --- Routing -------------------------------------------------------------------------------

        [Test]
        public void TheWayRoundACornerIsThroughTheDoorways()
        {
            var layout = new GateLayout(Turning());
            var inTheHall = new Vec3(3f, 0f, 9.5f); // the doorway east is not in plain sight from here
            var inTheEnd = new Vec3(21f, 0f, 18f);

            var first = layout.NextWaypoint(inTheHall, inTheEnd);
            Assert.That(first, Is.EqualTo(new Vec3(4.25f, 0f, 5f)), "the hall side of the doorway into the passage");
            Assert.That(layout.NextWaypoint(first, inTheEnd), Is.EqualTo(new Vec3(6.75f, 0f, 5f)), "in front of it: through to the passage side");
            Assert.That(layout.NextWaypoint(new Vec3(16f, 0f, 0f), inTheEnd), Is.EqualTo(new Vec3(21f, 0f, 12.75f)), "in the den's corner, the doorway north in plain sight: through to the end room's side of it");
            Assert.That(layout.NextWaypoint(new Vec3(21f, 0f, 8f), inTheEnd), Is.EqualTo(inTheEnd), "in plain sight through the doorway: straight there");
            Assert.That(layout.NextWaypoint(new Vec3(21f, 0f, 14f), inTheEnd), Is.EqualTo(inTheEnd), "in the same room: straight there");
        }

        [Test]
        public void TheWayRoundALoopTakesTheFewestDoorways()
        {
            var layout = new GateLayout(Loop());
            // From a to d is two doorways either way; the first listed (north, through b) wins, the same everywhere.
            Assert.That(layout.NextWaypoint(new Vec3(0f, 0f, 9f), new Vec3(11f, 0f, 16f)), Is.EqualTo(new Vec3(0f, 0f, 11.75f)));
            // From c, d is one doorway away: straight up.
            Assert.That(layout.NextWaypoint(new Vec3(7f, 0f, 2f), new Vec3(11f, 0f, 16f)), Is.EqualTo(new Vec3(11f, 0f, 11.75f)));
        }

        [Test]
        public void AnEnemyChasesRoundCornersThroughTheDoorways()
        {
            var world = World(Turning());
            var chaser = world.SpawnEnemy(Chaser, new Vec3(21f, 0f, 18f)); // in the end room, two turns and three doorways away
            world.PlacePlayer(P1, new Vec3(-3f, 0f, 8f));

            Step(world, 60 * 20);

            Assert.That(world.Gate.Layout.RoomAt(world.GetEnemy(chaser).Position), Is.EqualTo(0), "it reached the hall");
        }

        [Test]
        public void ABotFindsItsWayThroughTurnsAndClearsTheGate()
        {
            var world = World(Turning(new RoomSpawn(Dummy(), new Vec3(-3f, 0f, 2f)), new RoomSpawn(Dummy(), new Vec3(3f, 0f, -2f))));
            var bot = new BotBrain(seed: 1);

            for (var i = 0; i < 60 * 90 && !world.Gate.IsCleared; i++)
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [P1] = bot.Next(world, P1, world.Events) });

            Assert.That(world.Gate.IsCleared, Is.True, "through two turns, into the side room and on to the end");
            Assert.That(world.Gate.IsCheckpointActivated(0), Is.True, "it called at the den's checkpoint on the way");
            Assert.That(world.Gate.RoomState(3), Is.EqualTo(RoomState.Cleared), "it cleared the side room too");
        }

        // --- The gate's rules on branches -------------------------------------------------------

        [Test]
        public void ASideRoomNeedNotBeClearedToClearTheGate()
        {
            var world = World(Turning(new RoomSpawn(Dummy(), Vec3.Zero)));
            world.PlacePlayer(P1, new Vec3(21f, 0f, 17f)); // the end room fills
            Step(world);
            foreach (var id in world.EnemyIds.ToList()) world.DespawnEnemy(id); // its fight is won
            Step(world);
            Assert.That(world.Gate.RoomState(4), Is.EqualTo(RoomState.Cleared));
            Assert.That(world.Gate.RoomState(3), Is.EqualTo(RoomState.NotEntered), "nobody went into the nook");

            Assert.That(world.Gate.IsCleared, Is.True, "every room but the side room is cleared");
        }

        [Test]
        public void ASideRoomStillFillsWhenSomeoneGoesIn()
        {
            var world = World(Turning());
            world.PlacePlayer(P1, new Vec3(21f, 0f, -5f));
            Step(world);
            Assert.That(world.Gate.RoomState(3), Is.EqualTo(RoomState.Entered));
            Assert.That(world.EnemyIds.Count(), Is.EqualTo(1));
        }

        [Test]
        public void CheckpointsCountOutwardsFromTheEntrance()
        {
            // Listed out of order: the room furthest in comes first in the list.
            var gate = new GateDefinition
            {
                Id = "order", Name = "Order",
                Rooms = { Room("hall", 10f, 10f), Room("far", 10f, 10f, checkpoint: true), Room("near", 10f, 10f, checkpoint: true) },
                Doorways = { Door(0, RoomSide.North, 2), Door(2, RoomSide.North, 1) },
            };

            var layout = new GateLayout(gate);

            Assert.That(layout.Checkpoints.Select(c => c.Room), Is.EqualTo(new[] { 2, 1 }), "checkpoint 1 is the nearer; the latest is the furthest reached");
        }

        [Test]
        public void ASnapshotOfAGateThatTurnsRestoresTheSame()
        {
            var gate = Turning(new RoomSpawn(Dummy(1000), Vec3.Zero));
            var world = World(gate);
            world.PlacePlayer(P1, new Vec3(21f, 0f, 17f));
            Step(world, 3);

            var copy = SimulationWorld.FromSnapshot(new SimulationConfig
            {
                TickRate = 60, PlayerMoveSpeed = 5f,
                Progression = new ProgressionDefinition
                {
                    LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10,
                },
                Gates = new[] { gate },
            }, world.CaptureSnapshot());

            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()));
            Assert.That(copy.Gate.Layout.Rooms.Select(Box), Is.EqualTo(world.Gate.Layout.Rooms.Select(Box)));
        }

        // --- The content check ---------------------------------------------------------------------

        [Test]
        public void SoundGatesPassTheCheck()
        {
            Assert.That(GateCheck.Problems(Turning()), Is.Empty);
            Assert.That(GateCheck.Problems(Loop()), Is.Empty);
        }

        [Test]
        public void TheCheckCatchesRoomsThatOverlap()
        {
            var gate = new GateDefinition
            {
                Id = "x", Rooms = { Room("a", 10f, 10f, checkpoint: true), Room("b", 10f, 10f), Room("c", 10f, 10f) },
                Doorways = { Door(0, RoomSide.North, 1), Door(0, RoomSide.North, 2, shift: 4f) },
            };
            Assert.That(GateCheck.Problems(gate), Has.Some.EqualTo("'b' and 'c' overlap"));
            Assert.Throws<System.ArgumentException>(() => new GateLayout(gate), "a gate that cannot be laid out cannot be run");
        }

        [Test]
        public void TheCheckCatchesRoomsTooCloseForAWall()
        {
            var gate = new GateDefinition
            {
                Id = "x", Rooms = { Room("a", 10f, 10f, checkpoint: true), Room("b", 10f, 10f), Room("c", 10f, 22f) },
                Doorways = { Door(0, RoomSide.North, 1, shift: 0.5f), Door(0, RoomSide.East, 2, shift: 11f) },
            };
            Assert.That(GateCheck.Problems(gate), Has.Some.StartsWith("'b' and 'c' are too close"));
        }

        [Test]
        public void TheCheckCatchesADoorwayThatLeadsNowhere()
        {
            var gate = new GateDefinition { Id = "x", Rooms = { Room("a", 10f, 10f, checkpoint: true), Room("b", 10f, 10f) }, Doorways = { Door(0, RoomSide.North, 1), Door(1, RoomSide.East, -1) } };
            Assert.That(GateCheck.Problems(gate), Has.Some.EqualTo("a doorway on 'b' leads nowhere"));
        }

        [Test]
        public void TheCheckCatchesALoopThatDoesNotLineUp()
        {
            var gate = Loop();
            gate.Doorways[1].Shift = 3f; // c sits 3 m further north, so its way north into d misses
            Assert.That(GateCheck.Problems(gate), Has.Some.StartsWith("the doorway from 'c' to 'd' does not line up"));
        }

        [Test]
        public void TheCheckCatchesARoomThatCannotBeReached()
        {
            var gate = new GateDefinition
            {
                Id = "x", Rooms = { Room("a", 10f, 10f, checkpoint: true), Room("b", 10f, 10f), Room("lost", 10f, 10f) },
                Doorways = { Door(0, RoomSide.North, 1) },
            };
            Assert.That(GateCheck.Problems(gate), Has.Some.EqualTo("'lost' cannot be reached from the entrance"));
        }

        [Test]
        public void TheCheckCatchesABossRoomThatIsNotAtAnEnd()
        {
            var branched = new GateDefinition
            {
                Id = "x",
                Rooms = { Room("a", 10f, 10f, checkpoint: true), Room("throne", 10f, 10f, spawns: new RoomSpawn(Boss, Vec3.Zero)), Room("beyond", 10f, 10f) },
                Doorways = { Door(0, RoomSide.North, 1), Door(1, RoomSide.North, 2) },
            };
            Assert.That(GateCheck.Problems(branched), Has.Some.StartsWith("the boss room 'throne' is not at an end"));

            var line = new GateDefinition { Id = "y", Rooms = { Room("a", 10f, 10f, checkpoint: true), Room("throne", 10f, 10f, spawns: new RoomSpawn(Boss, Vec3.Zero)), Room("beyond", 10f, 10f) } };
            Assert.That(GateCheck.Problems(line), Has.Some.StartsWith("the boss room 'throne' is not at an end: it must be the last room"));

            branched.Doorways.RemoveAt(1);
            branched.Doorways.Add(Door(0, RoomSide.East, 2));
            Assert.That(GateCheck.Problems(branched), Is.Empty, "at the end of its own branch");
        }

        [Test]
        public void TheCheckCatchesAGateWithNoCheckpoint()
        {
            var gate = new GateDefinition { Id = "x", Rooms = { Room("a", 10f, 10f), Room("b", 10f, 10f) }, Doorways = { Door(0, RoomSide.North, 1) } };
            Assert.That(GateCheck.Problems(gate), Is.EqualTo(new[] { "it has no checkpoint" }));
        }
    }
}
