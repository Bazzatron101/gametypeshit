using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Ticket 72: before it, a room piece held its own enemies and a gate was a list of pieces. This moves each
    /// piece's enemies into an encounter of the same name (in Assets/Data/Encounters) and turns each gate's list
    /// into room entries that pair the piece with that encounter, so nothing is copied by hand. Gates play exactly
    /// as before. Safe to run again: anything already split is left alone.
    /// </summary>
    public static class RoomEncounterSplit
    {
        public const string EncounterFolder = "Assets/Data/Encounters";

        [MenuItem("Hunter System/Split Rooms Into Encounters")]
        public static void SplitFromMenu()
        {
            var (encounters, gates) = Split();
            Debug.Log($"Split rooms into encounters: {encounters} encounter(s) made, {gates} gate(s) converted.");
        }

        /// <returns>How many encounters were made and how many gates converted.</returns>
        public static (int encounters, int gates) Split()
        {
            var made = 0;
            var byRoom = new Dictionary<RoomPieceAsset, EncounterAsset>();
            foreach (var room in Find<RoomPieceAsset>())
            {
                if (!room.HasLegacyEnemies) continue;
                var encounter = EncounterFor(room);
                if (encounter == null)
                {
                    encounter = ScriptableObject.CreateInstance<EncounterAsset>();
                    var (spawns, boss, bossAt) = room.TakeLegacyEnemies();
                    encounter.Set(spawns, boss, bossAt);
                    EnsureFolder();
                    AssetDatabase.CreateAsset(encounter, PathFor(room));
                    made++;
                }
                else room.TakeLegacyEnemies(); // split before, but the room was not saved: the encounter stands
                EditorUtility.SetDirty(room);
                byRoom[room] = encounter;
            }

            var converted = 0;
            foreach (var gate in Find<GateDefinitionAsset>())
            {
                if (gate.LegacyRooms.Count == 0) continue;
                var entries = gate.LegacyRooms.Where(r => r != null)
                    .Select(r => new GateDefinitionAsset.RoomEntry(r, byRoom.TryGetValue(r, out var e) ? e : EncounterFor(r)))
                    .ToArray();
                gate.ReplaceLegacyRooms(entries);
                EditorUtility.SetDirty(gate);
                converted++;
            }

            if (made > 0 || converted > 0) AssetDatabase.SaveAssets();
            return (made, converted);
        }

        /// <summary>The encounter split from <paramref name="room"/>, if there is one.</summary>
        private static EncounterAsset EncounterFor(RoomPieceAsset room) => AssetDatabase.LoadAssetAtPath<EncounterAsset>(PathFor(room));

        private static string PathFor(RoomPieceAsset room) => $"{EncounterFolder}/{room.name}.asset";

        private static IEnumerable<T> Find<T>() where T : Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}")
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(a => a != null)
                .ToList(); // loaded up front: creating assets while enumerating the search is not safe

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(EncounterFolder)) AssetDatabase.CreateFolder("Assets/Data", "Encounters");
        }
    }
}
