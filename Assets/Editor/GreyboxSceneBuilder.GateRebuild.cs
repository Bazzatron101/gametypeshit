using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Today's story gates rebuilt from the new pieces (ticket 79): the Goblin Warren and Thornwood Hollow get turns, a side room and room features;
    /// the class trials stay short and straight. A gate made before this keeps its Inspector values, so the rework runs once, on a gate that still has
    /// no doorways. Room order is kept (the new side room goes last) so anything that names a room by its number still finds it.
    /// </summary>
    public static partial class GreyboxSceneBuilder
    {
        private static RoomPieceAsset.Feature CoverFeature(float x, float z, float radius) =>
            new RoomPieceAsset.Feature { kind = RoomFeatureKind.Cover, offset = new Vector3(x, 0f, z), radius = radius };

        private static RoomPieceAsset.Feature TrapFeature(float x, float z, float radius, int damage = 18) =>
            new RoomPieceAsset.Feature { kind = RoomFeatureKind.Trap, offset = new Vector3(x, 0f, z), radius = radius, trap = TrapKind.Spikes, restSeconds = 2.5f, warnSeconds = 1f, armedSeconds = 0.8f, damage = damage };

        private static RoomPieceAsset.Feature ChestFeature(float x, float z) =>
            new RoomPieceAsset.Feature { kind = RoomFeatureKind.Chest, offset = new Vector3(x, 0f, z), radius = 1f };

        /// <summary>A room piece made with features (once; after that the Inspector's list stands).</summary>
        private static RoomPieceAsset FeaturedRoom(string name, float width, float length, bool checkpoint, params RoomPieceAsset.Feature[] features) =>
            GetOrCreate<RoomPieceAsset>("Rooms", name, a => { a.Set(width, length, checkpoint); a.SetFeatures(features); });

        private static GateDefinitionAsset.DoorwayEntry Door(RoomSide side, string to, float shift = 0f) => new GateDefinitionAsset.DoorwayEntry(side, to, shift);

        private static GateDefinitionAsset.RoomEntry Entry(RoomPieceAsset piece, EncounterAsset encounter, string label, bool turned = false, bool side = false, params GateDefinitionAsset.DoorwayEntry[] doors) =>
            new GateDefinitionAsset.RoomEntry(piece, encounter, label, turned, side, doors);

        /// <summary>
        /// The Goblin Warren as a layout (ticket 79): entrance, corridor, den, then a turn east through a corridor lying east-west to the guard room,
        /// north again to the great hall (with a larder off its west side, a dead end with a chest), the antechamber and the Warlord. The den has pillars,
        /// the guard room a spike trap, the great hall two pillars.
        /// </summary>
        private static GateDefinitionAsset.RoomEntry[] BuildWarrenEntries()
        {
            var goblin = GetOrCreateGoblinDefinition();
            var hobgoblin = GetOrCreateHobgoblinDefinition();
            var entrance = GetOrCreateRoom("Entrance Hall", 10f, 10f, checkpoint: false);
            var corridor = GetOrCreateRoom("Corridor", 4f, 8f, checkpoint: false);
            var den = FeaturedRoom("Warren Den", 14f, 18f, true, CoverFeature(-4.5f, -3f, 0.8f), CoverFeature(4.5f, -3f, 0.8f)); // off the line between the way in and the way out, so a bot is never pinned on one
            var guard = FeaturedRoom("Warren Guard Room", 16f, 20f, true, TrapFeature(0f, -1f, 1.8f));
            var hall = FeaturedRoom("Warren Great Hall", 18f, 22f, false, CoverFeature(-5f, -2f, 0.9f), CoverFeature(5f, -2f, 0.9f));
            var larder = FeaturedRoom("Warren Larder", 8f, 10f, false, ChestFeature(0f, 1f));
            var antechamber = GetOrCreateRoom("Antechamber", 8f, 8f, checkpoint: true);
            var guardEncounter = GetOrCreateEncounter("Guard Room", At(goblin, -5f, 3f), At(goblin, 5f, 3f), At(goblin, -3f, 7f), At(goblin, 3f, 7f), At(hobgoblin, 0f, 8f));
            var hallEncounter = GetOrCreateEncounter("Great Hall", At(goblin, -6f, 2f), At(goblin, 6f, 2f), At(goblin, -3f, 6f), At(goblin, 3f, 6f), At(hobgoblin, -4f, 9f), At(hobgoblin, 4f, 9f));
            var warlord = WarlordChamber();
            return new[]
            {
                Entry(entrance, null, "entrance", doors: Door(RoomSide.North, "c1")),
                Entry(corridor, null, "c1", doors: Door(RoomSide.North, "den")),
                Entry(den, GoblinDenEncounter(), "den", doors: Door(RoomSide.East, "c2")),
                Entry(corridor, null, "c2", turned: true, doors: Door(RoomSide.East, "guard")),
                Entry(guard, guardEncounter, "guard", doors: Door(RoomSide.North, "c3")),
                Entry(corridor, null, "c3", doors: Door(RoomSide.North, "hall")),
                Entry(hall, hallEncounter, "hall", doors: new[] { Door(RoomSide.North, "ante"), Door(RoomSide.West, "larder") }),
                Entry(antechamber, null, "ante", doors: Door(RoomSide.North, "warlord")),
                Entry(warlord.room, warlord.encounter, "warlord"),
                Entry(larder, null, "larder", side: true),
            };
        }

        /// <summary>Thornwood Hollow as a layout (ticket 79): a turn east through a lying corridor into the hollow den (pillars and a spike trap), with a root cellar off it, a dead end with a chest.</summary>
        private static GateDefinitionAsset.RoomEntry[] BuildThornwoodEntries()
        {
            var entrance = GetOrCreateRoom("Entrance Hall", 10f, 10f, checkpoint: false);
            var corridor = GetOrCreateRoom("Corridor", 4f, 8f, checkpoint: false);
            var den = FeaturedRoom("Hollow Den", 14f, 18f, true, CoverFeature(-4.5f, 3f, 0.8f), CoverFeature(4.5f, 3f, 0.8f), TrapFeature(0f, -4f, 1.5f));
            var cellar = FeaturedRoom("Root Cellar", 8f, 8f, false, ChestFeature(0f, 0f));
            return new[]
            {
                Entry(entrance, null, "entrance", doors: Door(RoomSide.East, "c1")),
                Entry(corridor, null, "c1", turned: true, doors: Door(RoomSide.East, "den")),
                Entry(den, GoblinDenEncounter(), "den", doors: Door(RoomSide.North, "cellar")),
                Entry(cellar, null, "cellar", side: true),
            };
        }

        /// <summary>Reworks the warren and the hollow once, while they have no doorways (a gate made before ticket 79).</summary>
        private static void ReworkGatesWithTheNewPieces(GateDefinitionAsset[] gates)
        {
            foreach (var gate in gates)
            {
                if (gate == null || gate.Rooms.Any(r => r.doorways != null && r.doorways.Length > 0)) continue;
                RoomEntryList(gate.Id, out var entries);
                if (entries == null) continue;
                gate.SetRoomEntries(entries);
                EditorUtility.SetDirty(gate);
            }
        }

        private static void RoomEntryList(string gateId, out GateDefinitionAsset.RoomEntry[] entries) =>
            entries = gateId == "goblin-warren" ? BuildWarrenEntries() : gateId == "thornwood-hollow" ? BuildThornwoodEntries() : null;
    }
}
