using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// One piece of the room kit (ticket 17): a room's shape (a rectangle) and, optionally, a checkpoint. Who waits in
    /// it is the gate's choice, an <see cref="EncounterAsset"/> paired with it (ticket 72). Pieces are reused across
    /// gates; a gate is a list of them. The simulation only ever sees the plain <see cref="RoomDefinition"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Room Piece", fileName = "NewRoom")]
    public sealed class RoomPieceAsset : ScriptableObject
    {
        [SerializeField, Min(1f), Tooltip("Across the gate's direction of travel, in metres")] private float width = 10f;
        [SerializeField, Min(1f), Tooltip("Along the gate's direction of travel, in metres")] private float length = 10f;
        [SerializeField] private bool hasCheckpoint;
        [SerializeField, Tooltip("From the room's centre, in metres")] private Vector3 checkpointOffset;
        [SerializeField, Tooltip("Ore veins in this room (ticket 129), from the room's centre, in metres")] private Vector3[] veins = new Vector3[0];

        public System.Collections.Generic.IReadOnlyList<Vector3> Veins => veins ?? new Vector3[0];

        /// <summary>For editor tooling (ticket 129).</summary>
        public void SetVeins(Vector3[] places) => veins = places ?? new Vector3[0];

        // Before ticket 72 a room piece held its own enemies. Only "Hunter System/Split Rooms Into Encounters" reads
        // these, to move them into an encounter; the content check fails while any are left.
        [SerializeField, HideInInspector] private EncounterAsset.Spawn[] spawns = new EncounterAsset.Spawn[0];
        [SerializeField, HideInInspector] private BossDefinitionAsset boss;
        [SerializeField, HideInInspector] private Vector3 bossOffset;

        public float Width => width;
        public float Length => length;
        public bool HasCheckpoint => hasCheckpoint;
        public Vector3 CheckpointOffset => checkpointOffset;

        /// <summary>Enemies still held the pre-ticket-72 way, waiting to be split into an encounter.</summary>
        public bool HasLegacyEnemies => (spawns != null && spawns.Length > 0) || boss != null;

        /// <summary>
        /// The room, with <paramref name="encounter"/>'s enemies in it (none when it is null).
        /// </summary>
        /// <param name="enemies">One simulation definition per enemy asset, shared by every room (see <see cref="EncounterAsset.AddTo"/>).</param>
        public RoomDefinition ToDefinition(EncounterAsset encounter, Dictionary<ScriptableObject, EnemyDefinition> enemies)
        {
            var room = new RoomDefinition
            {
                Width = width,
                Length = length,
                HasCheckpoint = hasCheckpoint,
                CheckpointOffset = new Vec3(checkpointOffset.x, 0f, checkpointOffset.z),
            };
            foreach (var vein in veins ?? new Vector3[0]) room.Veins.Add(new Vec3(vein.x, 0f, vein.z));
            if (encounter != null) encounter.AddTo(room, enemies);
            return room;
        }

        /// <summary>For the split step: hands over the pre-ticket-72 enemies and forgets them.</summary>
        public (EncounterAsset.Spawn[] spawns, BossDefinitionAsset boss, Vector3 bossOffset) TakeLegacyEnemies()
        {
            var taken = (spawns ?? new EncounterAsset.Spawn[0], boss, bossOffset);
            spawns = new EncounterAsset.Spawn[0];
            boss = null;
            bossOffset = Vector3.zero;
            return taken;
        }

        /// <summary>For editor tooling that creates pieces in code.</summary>
        public void Set(float roomWidth, float roomLength, bool checkpoint = false, Vector3 checkpointAt = default)
        {
            width = roomWidth;
            length = roomLength;
            hasCheckpoint = checkpoint;
            checkpointOffset = checkpointAt;
        }
    }
}
