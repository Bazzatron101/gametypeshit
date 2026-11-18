using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Encounters (ticket 72): who waits in a room is its own piece, paired with a room piece by the gate. The same room
    /// can hold different fights, one fight can go in different rooms, a room can be empty, and the content check
    /// warns when an encounter does not fit its room. The simulation still gets rooms with their spawns.
    /// </summary>
    public class EncounterTest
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

        private EnemyDefinitionAsset Enemy(string name)
        {
            var enemy = Make<EnemyDefinitionAsset>(name);
            enemy.SetStats(name, maxHealth: 20, moveSpeed: 2f, stopDistance: 1f);
            return enemy;
        }

        private RoomPieceAsset Room(string name, float width, float length, bool checkpoint = false)
        {
            var room = Make<RoomPieceAsset>(name);
            room.Set(width, length, checkpoint);
            return room;
        }

        private EncounterAsset Encounter(string name, params (EnemyDefinitionAsset enemy, float x, float z)[] spawns)
        {
            var encounter = Make<EncounterAsset>(name);
            encounter.Set(spawns.Select(s => new EncounterAsset.Spawn { enemy = s.enemy, offset = new Vector3(s.x, 0f, s.z) }).ToArray());
            return encounter;
        }

        private GateDefinitionAsset Gate(params GateDefinitionAsset.RoomEntry[] rooms)
        {
            var gate = Make<GateDefinitionAsset>("Test Gate");
            gate.Set("test-gate", "Test Gate", rooms);
            return gate;
        }

        private static GateDefinition Definition(GateDefinitionAsset gate) => gate.ToDefinition(new Dictionary<ScriptableObject, EnemyDefinition>());

        [Test]
        public void ARoomHoldsTheEncounterItIsPairedWith()
        {
            var goblin = Enemy("Goblin");
            var wolf = Enemy("Wolf");
            var den = Room("Den", 14f, 18f, checkpoint: true);
            var goblins = Encounter("Goblins", (goblin, -4f, 4f), (goblin, 4f, 4f));
            var wolves = Encounter("Wolves", (wolf, 0f, 6f));

            var gate = Definition(Gate(new GateDefinitionAsset.RoomEntry(den, goblins), new GateDefinitionAsset.RoomEntry(den, wolves)));

            Assert.That(gate.Rooms.Count, Is.EqualTo(2));
            Assert.That(gate.Rooms.Select(r => (r.Width, r.Length, r.HasCheckpoint)), Has.All.EqualTo((14f, 18f, true)), "both rooms are the den's shape");
            Assert.That(gate.Rooms[0].Spawns.Select(s => (s.Enemy.Name, s.OffsetFromCentre)),
                Is.EqualTo(new[] { ("Goblin", new Vec3(-4f, 0f, 4f)), ("Goblin", new Vec3(4f, 0f, 4f)) }), "the same room, one fight");
            Assert.That(gate.Rooms[1].Spawns.Select(s => (s.Enemy.Name, s.OffsetFromCentre)),
                Is.EqualTo(new[] { ("Wolf", new Vec3(0f, 0f, 6f)) }), "the same room, another fight");
        }

        [Test]
        public void OneEncounterFitsDifferentRoomsAndSharesItsEnemies()
        {
            var goblin = Enemy("Goblin");
            var goblins = Encounter("Goblins", (goblin, 0f, 3f));
            var small = Room("Small", 10f, 10f);
            var big = Room("Big", 20f, 30f);

            var gate = Definition(Gate(new GateDefinitionAsset.RoomEntry(small, goblins), new GateDefinitionAsset.RoomEntry(big, goblins)));

            Assert.That(gate.Rooms.Select(r => (r.Width, r.Length)), Is.EqualTo(new[] { (10f, 10f), (20f, 30f) }));
            Assert.That(gate.Rooms.Select(r => r.Spawns.Single().OffsetFromCentre), Has.All.EqualTo(new Vec3(0f, 0f, 3f)), "places are from each room's centre");
            Assert.That(gate.Rooms[0].Spawns[0].Enemy, Is.SameAs(gate.Rooms[1].Spawns[0].Enemy), "one definition per enemy, so snapshots stay small");
        }

        [Test]
        public void ARoomWithNoEncounterIsEmpty()
        {
            var hall = Room("Hall", 10f, 10f, checkpoint: true);

            var gate = Definition(Gate(new GateDefinitionAsset.RoomEntry(hall)));

            Assert.That(gate.Rooms.Single().Spawns, Is.Empty);
            Assert.That(gate.Rooms.Single().HasCheckpoint, Is.True, "the checkpoint is the room's, not the encounter's");
        }

        [Test]
        public void AnEncountersBossWaitsAfterItsSpawns()
        {
            var goblin = Enemy("Goblin");
            var warlord = Make<BossDefinitionAsset>("Warlord");
            warlord.Set("Warlord", health: 600, speed: 2f, stop: 1.8f, xp: 300,
                new[] { new BossDefinitionAsset.Attack { kind = BossAttackKind.Slam, damage = 10, windupSeconds = 1f, cooldownSeconds = 1f, radius = 3f } },
                new BossDefinitionAsset.Add[0]);
            var chamber = Make<EncounterAsset>("Chamber");
            chamber.Set(new[] { new EncounterAsset.Spawn { enemy = goblin, offset = new Vector3(2f, 0f, 0f) } }, warlord, new Vector3(0f, 0f, 6f));

            var room = Definition(Gate(new GateDefinitionAsset.RoomEntry(Room("Chamber", 22f, 26f), chamber))).Rooms.Single();

            Assert.That(room.Spawns.Count, Is.EqualTo(2));
            Assert.That(room.Spawns[1].Enemy.Boss, Is.Not.Null, "the boss");
            Assert.That(room.Spawns[1].OffsetFromCentre, Is.EqualTo(new Vec3(0f, 0f, 6f)));
        }

        [Test]
        public void TheContentCheckWarnsWhenAnEncounterDoesNotFitItsRoom()
        {
            var goblin = Enemy("Goblin");
            var spread = Encounter("Spread", (goblin, 0f, 0f), (goblin, 6f, 0f), (goblin, 0f, -9f));
            var wide = Room("Wide", 14f, 18f);
            var narrow = Room("Narrow", 4f, 8f);

            Assert.That(Gate(new GateDefinitionAsset.RoomEntry(wide, spread)).EncounterProblems(), Is.Empty, "it fits the wide room (edges count as in)");

            var problems = Gate(new GateDefinitionAsset.RoomEntry(wide), new GateDefinitionAsset.RoomEntry(narrow, spread)).EncounterProblems().ToList();
            Assert.That(problems.Count, Is.EqualTo(2), string.Join("\n", problems));
            Assert.That(problems, Has.All.StartsWith("room 2 (Narrow): Spread's spawn"));
            Assert.That(problems[0], Does.Contain("spawn 2"));
            Assert.That(problems[1], Does.Contain("spawn 3"));
        }

        [Test]
        public void TheContentCheckWarnsWhenABossWaitsOutsideItsRoom()
        {
            var warlord = Make<BossDefinitionAsset>("Warlord");
            var chamber = Make<EncounterAsset>("Chamber");
            chamber.Set(new EncounterAsset.Spawn[0], warlord, new Vector3(0f, 0f, 6f));

            Assert.That(chamber.PlacesOutside(22f, 26f), Is.Empty);
            Assert.That(chamber.PlacesOutside(10f, 10f).Single(), Does.StartWith("the boss (Warlord)"));
        }

        // --- Doorways (ticket 73): rooms named by label in the asset, by number in the simulation ----------------

        [Test]
        public void DoorwaysNameRoomsByLabel()
        {
            var hall = Room("Hall", 10f, 10f);
            var den = Room("Den", 12f, 12f, checkpoint: true);
            var gate = Gate(
                new GateDefinitionAsset.RoomEntry(hall, label: "hall", doorways: new[] { new GateDefinitionAsset.DoorwayEntry(RoomSide.East, "passage") }),
                new GateDefinitionAsset.RoomEntry(den, label: "den", sideRoom: true),
                new GateDefinitionAsset.RoomEntry(Room("Corridor", 4f, 8f), label: "passage", turned: true,
                    doorways: new[] { new GateDefinitionAsset.DoorwayEntry(RoomSide.East, "den", shift: 1f, width: 2f) }));

            var definition = Definition(gate);

            Assert.That(definition.Doorways.Select(d => (d.From, d.Side, d.To, d.Shift, d.Width)), Is.EqualTo(new[]
            {
                (0, RoomSide.East, 2, 0f, GateLayout.DefaultDoorwayWidth), // no width given: the usual
                (2, RoomSide.East, 1, 1f, 2f),
            }));
            Assert.That(definition.Rooms.Select(r => (r.Label, r.Turned, r.IsSideRoom)), Is.EqualTo(new[] { ("hall", false, false), ("den", false, true), ("passage", true, false) }));
            Assert.That(gate.RoomProblems(), Is.Empty);
            Assert.That(new GateLayout(definition).IsStraightLine, Is.False);
        }

        [Test]
        public void TheContentCheckCatchesBadLabels()
        {
            var room = Room("Hall", 10f, 10f, checkpoint: true);
            var gate = Gate(
                new GateDefinitionAsset.RoomEntry(room, label: "hall", doorways: new[] { new GateDefinitionAsset.DoorwayEntry(RoomSide.North, "nowhere") }),
                new GateDefinitionAsset.RoomEntry(room, label: "hall"));

            var problems = gate.RoomProblems().ToList();

            Assert.That(problems, Has.Member("two rooms are labelled 'hall'"));
            Assert.That(problems, Has.Member("a doorway on 'hall' leads to 'nowhere', which this gate does not have"));
        }

        [Test]
        public void AGateWithoutLabelsOrDoorwaysIsAStraightLine()
        {
            var gate = Gate(new GateDefinitionAsset.RoomEntry(Room("Hall", 10f, 10f)), new GateDefinitionAsset.RoomEntry(Room("Den", 14f, 18f, checkpoint: true)));

            var definition = Definition(gate);

            Assert.That(definition.Doorways, Is.Empty);
            Assert.That(definition.Rooms.Select(r => r.Label), Is.EqualTo(new[] { "Hall, room 1", "Den, room 2" }), "named for the content check by piece and number");
            Assert.That(new GateLayout(definition).IsStraightLine, Is.True);
            Assert.That(gate.RoomProblems(), Is.Empty);
        }
    }
}
