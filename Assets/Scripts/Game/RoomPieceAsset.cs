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
        [SerializeField, Tooltip("The floor inside the box (ticket 75): the whole box, a circle as wide as its shorter side, or the union of the parts below")] private RoomShape shape;
        [System.Serializable]
        public struct Part
        {
            [Tooltip("From the room's centre, in metres")] public Vector3 offset;
            [Min(0.5f)] public float width, length;
        }
        [SerializeField, Tooltip("For a Parts room: the rectangles that make the floor (an L, alcoves, a T); width and length above are the box round them")] private Part[] parts = new Part[0];
        [SerializeField] private bool hasCheckpoint;
        [SerializeField, Tooltip("From the room's centre, in metres")] private Vector3 checkpointOffset;
        [SerializeField, Tooltip("Ore veins in this room (ticket 129), from the room's centre, in metres")] private Vector3[] veins = new Vector3[0];

        [System.Serializable]
        public struct Feature
        {
            public RoomFeatureKind kind;
            [Tooltip("From the room's centre, in metres")] public Vector3 offset;
            [Min(0.1f), Tooltip("Cover: the pillar's radius. Trap: the area it covers")] public float radius;
            [Tooltip("Ledge and stairs: across X and along Z before the room turns")] public float width, depth;
            [Tooltip("Ledge: how high it stands. Stairs: how high they climb")] public float height;
            [Tooltip("Stairs climb toward this side")] public RoomSide riseToward;
            public TrapKind trap;
            [Tooltip("Trap: seconds at rest, of warning, and of hurting")] public float restSeconds, warnSeconds, armedSeconds;
            [Min(1), Tooltip("Trap: damage each half second while it hurts, to hunters and enemies")] public int damage;
        }

        [SerializeField, Tooltip("Cover, traps, chests, ledges and stairs in this room (ticket 76)")] private Feature[] features = new Feature[0];

        public System.Collections.Generic.IReadOnlyList<Feature> Features => features ?? new Feature[0];

        /// <summary>For editor tooling (ticket 76).</summary>
        public void SetFeatures(Feature[] list) => features = list ?? new Feature[0];

        public System.Collections.Generic.IReadOnlyList<Vector3> Veins => veins ?? new Vector3[0];

        /// <summary>For editor tooling (ticket 129).</summary>
        public void SetVeins(Vector3[] places) => veins = places ?? new Vector3[0];

        // Before ticket 72 a room piece held its own enemies. Only "Hunter System/Split Rooms Into Encounters" reads
        // these, to move them into an encounter; the content check fails while any are left.
        [SerializeField, HideInInspector] private EncounterAsset.Spawn[] spawns = new EncounterAsset.Spawn[0];
        [SerializeField, HideInInspector] private BossDefinitionAsset boss;
        [SerializeField, HideInInspector] private Vector3 bossOffset;

        public RoomShape Shape => shape;
        public System.Collections.Generic.IReadOnlyList<Part> Parts => parts ?? new Part[0];

        /// <summary>For editor tooling (ticket 75).</summary>
        public void SetShape(RoomShape value, Part[] floorParts = null)
        {
            shape = value;
            parts = floorParts ?? new Part[0];
        }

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
                Shape = shape,
            };
            foreach (var part in parts ?? new Part[0]) room.Parts.Add(new RoomPart { Offset = new Vec3(part.offset.x, 0f, part.offset.z), Width = part.width, Length = part.length });
            foreach (var vein in veins ?? new Vector3[0]) room.Veins.Add(new Vec3(vein.x, 0f, vein.z));
            foreach (var f in features ?? new Feature[0])
                room.Features.Add(new RoomFeature
                {
                    Kind = f.kind, Offset = new Vec3(f.offset.x, 0f, f.offset.z), Radius = f.radius, Width = f.width, Depth = f.depth, Height = f.height, RiseToward = f.riseToward,
                    Trap = f.trap, RestSeconds = f.restSeconds, WarnSeconds = f.warnSeconds, ArmedSeconds = f.armedSeconds, Damage = f.damage,
                });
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
