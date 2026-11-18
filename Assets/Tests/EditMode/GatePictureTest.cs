using System.Collections.Generic;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The gate layout window (ticket 74) draws a <see cref="GatePicture"/>: a gate from its assets, placed by the game's own
    /// layout step. It holds rooms, doorways, spawns coloured by race, bosses, checkpoints and the entrance. A broken gate
    /// still draws: rooms with a problem are marked, rooms that cannot be placed are lined up below, and the content
    /// check's problems are listed.
    /// </summary>
    public class GatePictureTest
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void DestroyMade()
        {
            foreach (var asset in _made) Object.DestroyImmediate(asset);
            _made.Clear();
        }

        private T Make<T>(string name) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = name;
            _made.Add(asset);
            return asset;
        }

        private RoomPieceAsset Room(string name, float width, float length, bool checkpoint = false)
        {
            var room = Make<RoomPieceAsset>(name);
            room.Set(width, length, checkpoint);
            return room;
        }

        private EnemyDefinitionAsset Goblin()
        {
            var race = Make<RaceAsset>("Goblins");
            race.Set("goblins", "Goblins", Color.green, Vector3.one, new RaceAsset.TagDamage[0]);
            var goblin = Make<EnemyDefinitionAsset>("Goblin");
            goblin.SetStats("Goblin", maxHealth: 20, moveSpeed: 2f, stopDistance: 1f);
            goblin.SetRace(race);
            return goblin;
        }

        private EncounterAsset Encounter(params (EnemyDefinitionAsset enemy, float x, float z)[] spawns)
        {
            var encounter = Make<EncounterAsset>("Fight");
            encounter.Set(spawns.Select(s => new EncounterAsset.Spawn { enemy = s.enemy, offset = new Vector3(s.x, 0f, s.z) }).ToArray());
            return encounter;
        }

        private GateDefinitionAsset Gate(params GateDefinitionAsset.RoomEntry[] rooms)
        {
            var gate = Make<GateDefinitionAsset>("Test Gate");
            gate.Set("test-gate", "Test Gate", rooms);
            return gate;
        }

        private static GateDefinitionAsset.DoorwayEntry[] Door(RoomSide side, string to) => new[] { new GateDefinitionAsset.DoorwayEntry(side, to) };

        private static (float, float, float, float) Box(RoomRect r) => (r.MinX, r.MaxX, r.MinZ, r.MaxZ);

        [Test]
        public void ItDrawsAGateThatTurnsFromAbove()
        {
            var goblin = Goblin();
            var gate = Gate(
                new GateDefinitionAsset.RoomEntry(Room("Hall", 10f, 10f), label: "hall", doorways: Door(RoomSide.East, "passage")),
                new GateDefinitionAsset.RoomEntry(Room("Corridor", 4f, 8f), label: "passage", turned: true, doorways: Door(RoomSide.East, "den")),
                new GateDefinitionAsset.RoomEntry(Room("Den", 12f, 12f, checkpoint: true), Encounter((goblin, 0f, 4f)), label: "den"));

            var picture = GatePicture.Of(gate);

            Assert.That(picture.Problems, Is.Empty);
            Assert.That(picture.IsStraightLine, Is.False);
            Assert.That(picture.Rooms.Select(r => (r.Name, r.Placed, r.Turned)), Is.EqualTo(new[] { ("hall", true, false), ("passage", true, true), ("den", true, false) }));
            Assert.That(picture.Rooms.Select(r => Box(r.Rect)), Is.EqualTo(new[] { (-5f, 5f, 0f, 10f), (6f, 14f, 3f, 7f), (15f, 27f, -1f, 11f) }), "placed as the game places them");
            Assert.That(picture.Doorways.Count, Is.EqualTo(2));
            Assert.That(picture.Spawns.Single().At, Is.EqualTo(new Vec3(21f, 0f, 9f)), "4 m further in from the den's centre");
            Assert.That(picture.Spawns.Single().Color, Is.EqualTo(Color.green), "coloured by its race");
            Assert.That(picture.Checkpoints.Single(), Is.EqualTo(new Vec3(21f, 0f, 5f)));
            Assert.That(picture.Entrance, Is.EqualTo(new Vec3(0f, 0f, 2f)));
            Assert.That(picture.Rooms[2].Piece.name, Is.EqualTo("Den"), "a room knows its piece, to find it on a click");
        }

        [Test]
        public void ABossIsDrawnApartFromTheSpawns()
        {
            var warlord = Make<BossDefinitionAsset>("Warlord");
            warlord.Set("Goblin Warlord", health: 600, speed: 2f, stop: 1.8f, xp: 300,
                new[] { new BossDefinitionAsset.Attack { kind = BossAttackKind.Slam, damage = 10, windupSeconds = 1f, cooldownSeconds = 1f, radius = 3f } },
                new BossDefinitionAsset.Add[0]);
            var chamber = Make<EncounterAsset>("Chamber");
            chamber.Set(new EncounterAsset.Spawn[0], warlord, new Vector3(0f, 0f, 6f));
            var gate = Gate(new GateDefinitionAsset.RoomEntry(Room("Hall", 10f, 10f, checkpoint: true)), new GateDefinitionAsset.RoomEntry(Room("Chamber", 22f, 26f), chamber));

            var picture = GatePicture.Of(gate);

            Assert.That(picture.IsStraightLine, Is.True);
            Assert.That(picture.Spawns, Is.Empty);
            Assert.That(picture.Bosses.Single().Name, Is.EqualTo("Goblin Warlord"));
            Assert.That(picture.Bosses.Single().At, Is.EqualTo(new Vec3(0f, 0f, 29f)), "6 m in from the chamber's centre (z 10 to 36)");
            Assert.That(picture.Problems, Is.Empty);
        }

        [Test]
        public void ABrokenGateStillDrawsWithItsProblemsMarked()
        {
            var goblin = Goblin();
            var gate = Gate(
                new GateDefinitionAsset.RoomEntry(Room("Hall", 10f, 10f, checkpoint: true), label: "hall",
                    doorways: new[] { new GateDefinitionAsset.DoorwayEntry(RoomSide.North, "a"), new GateDefinitionAsset.DoorwayEntry(RoomSide.North, "b", shift: 4f) }),
                new GateDefinitionAsset.RoomEntry(Room("A", 10f, 10f), label: "a"),
                new GateDefinitionAsset.RoomEntry(Room("B", 10f, 10f), Encounter((goblin, 9f, 0f)), label: "b"),
                new GateDefinitionAsset.RoomEntry(Room("Lost", 6f, 6f), label: "lost"));

            var picture = GatePicture.Of(gate);

            Assert.That(picture.Problems, Has.Member("'a' and 'b' overlap"));
            Assert.That(picture.Problems, Has.Member("'lost' cannot be reached from the entrance"));
            Assert.That(picture.Problems, Has.Some.Contains("is outside the room"), "the spawn 9 m out in a 10 m room");
            Assert.That(picture.Rooms.Select(r => r.HasProblem), Is.EqualTo(new[] { false, true, true, true }));

            var lost = picture.Rooms[3];
            Assert.That(lost.Placed, Is.False);
            Assert.That(lost.Rect.MaxZ, Is.LessThan(0f), "lined up below the gate, where it can still be seen");
            Assert.That(lost.Rect.MaxX - lost.Rect.MinX, Is.EqualTo(6f));
            Assert.That(picture.Spawns.Single().Outside, Is.True);
        }

        [Test]
        public void AGateWithNoRoomsSaysSo()
        {
            var picture = GatePicture.Of(Gate());
            Assert.That(picture.Rooms, Is.Empty);
            Assert.That(picture.Bounds, Is.Null);
            Assert.That(picture.Problems, Is.EqualTo(new[] { "it has no rooms" }));
        }

        [Test]
        public void EveryGateInTheGameDrawsWithoutProblems()
        {
            var content = AssetDatabase.LoadAssetAtPath<GameContentAsset>("Assets/Data/GameContent.asset");
            Assert.That(content, Is.Not.Null);
            foreach (var gate in content.Gates)
            {
                var picture = GatePicture.Of(gate);
                Assert.That(picture.Problems, Is.Empty, gate.name);
                Assert.That(picture.Rooms, Has.All.Matches<GatePicture.Room>(r => r.Placed), gate.name);
                Assert.That(picture.Checkpoints, Is.Not.Empty, gate.name);
            }
        }
    }
}
