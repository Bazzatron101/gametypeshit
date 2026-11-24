using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// What the gate layout window draws for a gate (ticket 74), worked out from its assets as they are now. It holds the
    /// rooms (placed by the same layout step the game uses), doorways, spawns coloured by race, bosses, checkpoints, the
    /// entrance and the content check's problems. A broken gate still draws. Rooms that cannot be placed sit in a row
    /// below it, and rooms with a problem are marked. Kept apart from the window so tests can read it.
    /// </summary>
    public sealed class GatePicture
    {
        /// <summary>How far below the gate the rooms that could not be placed are lined up, in metres.</summary>
        private const float UnplacedGap = 6f;

        private static readonly Color NoRace = new Color(0.75f, 0.75f, 0.75f);

        public sealed class Room
        {
            public int Index;
            public string Name;
            public RoomRect Rect;

            /// <summary>False for a room the layout could not place; it is drawn in a row below the gate.</summary>
            public bool Placed;

            public bool SideRoom;

            /// <summary>The floor inside the box when it is not the whole box (ticket 75): the parts, or a circle. Null for a plain rectangle.</summary>
            public RoomFloor Shaped;
            public bool Turned;

            /// <summary>Some content check problem is about this room.</summary>
            public bool HasProblem;

            public RoomPieceAsset Piece;
            public EncounterAsset Encounter;
        }

        /// <summary>A spawn or a boss, where it stands.</summary>
        public struct Mark
        {
            public Vec3 At;
            public Color Color;
            public string Name;

            /// <summary>It stands outside its room: the encounter does not fit.</summary>
            public bool Outside;
        }

        public List<Room> Rooms { get; } = new List<Room>();
        public List<RoomRect> Doorways { get; } = new List<RoomRect>();
        /// <summary>A room feature (ticket 76), where it stands once the room is placed and turned.</summary>
        public struct FeatureMark
        {
            public RoomFeatureKind Kind;
            public Vec3 At;
            public float Radius;

            /// <summary>The floor a ledge or stairs cover.</summary>
            public RoomRect Rect;
        }

        public List<FeatureMark> Features { get; } = new List<FeatureMark>();

        public List<Mark> Spawns { get; } = new List<Mark>();
        public List<Mark> Bosses { get; } = new List<Mark>();
        public List<Vec3> Checkpoints { get; } = new List<Vec3>();
        public float CheckpointRadius { get; private set; }

        /// <summary>Where the party arrives; null when the entrance room has no place.</summary>
        public Vec3? Entrance { get; private set; }

        /// <summary>Every content check problem with the gate's rooms, in words.</summary>
        public List<string> Problems { get; } = new List<string>();

        /// <summary>True for a gate with no doorways: the straight line of ADR 0006.</summary>
        public bool IsStraightLine { get; private set; }

        /// <summary>Everything drawn, as (min x, max x, min z, max z); null when there is nothing to draw.</summary>
        public RoomRect? Bounds
        {
            get
            {
                if (Rooms.Count == 0) return null;
                return new RoomRect(Rooms.Min(r => r.Rect.MinX), Rooms.Max(r => r.Rect.MaxX), Rooms.Min(r => r.Rect.MinZ), Rooms.Max(r => r.Rect.MaxZ));
            }
        }

        public static GatePicture Of(GateDefinitionAsset asset, int floor = 0, uint? seed = null)
        {
            var picture = new GatePicture();
            if (asset == null) return picture;
            picture.Problems.AddRange(asset.LabelProblems());
            picture.Problems.AddRange(asset.EncounterProblems());

            // The simulation numbers rooms as ToDefinition does: entries with no piece are skipped.
            var entries = asset.RoomsOf(floor).Where(e => e.room != null).ToList();
            if (asset.Shuffled) entries = new List<GateDefinitionAsset.RoomEntry>(); // a shuffled gate has no list of its own: the roll below is what is drawn
            if (entries.Count == 0)
            {
                picture.Problems.Add("it has no rooms");
                return picture;
            }
            var definition = asset.ToDefinition(new Dictionary<ScriptableObject, EnemyDefinition>()).FloorAt(floor);
            if (asset.Shuffled)
            {
                var template = asset.ToDefinition(new Dictionary<ScriptableObject, EnemyDefinition>());
                definition = template.Rolled(seed ?? 0u); // ticket 78: the layout a seed gives; the window's button tries another
                entries = definition.Rooms.Select(r => new GateDefinitionAsset.RoomEntry { turned = r.Turned, sideRoom = r.IsSideRoom, label = r.Label }).ToList();
            }
            var sketch = GateLayout.Sketch(definition);
            picture.IsStraightLine = definition.Doorways.Count == 0;
            picture.CheckpointRadius = definition.CheckpointRadius;
            picture.Problems.AddRange(sketch.Problems.Select(p => p.Message));
            var troubled = new HashSet<int>(sketch.Problems.SelectMany(p => p.Rooms));

            for (var i = 0; i < entries.Count; i++)
            {
                var placed = sketch.Rooms[i];
                picture.Rooms.Add(new Room
                {
                    Index = i, Name = definition.Rooms[i].Label, Rect = placed ?? default, Placed = placed.HasValue,
                    SideRoom = entries[i].sideRoom, Turned = entries[i].turned, HasProblem = troubled.Contains(i),
                    Piece = entries[i].room, Encounter = entries[i].encounter,
                    Shaped = placed.HasValue && definition.Rooms[i].Shape != RoomShape.Rectangle ? GateLayout.FloorOf(definition.Rooms[i], placed.Value) : null,
                });
            }
            picture.LineUpUnplaced(definition);
            foreach (var doorway in sketch.Doorways) picture.Doorways.Add(doorway.Floor);

            for (var i = 0; i < entries.Count; i++)
            {
                var room = picture.Rooms[i];
                if (!room.Placed) continue;
                foreach (var spawn in definition.Rooms[i].Spawns)
                {
                    var at = sketch.InRoom(i, spawn.OffsetFromCentre);
                    var mark = new Mark
                    {
                        At = at, Name = spawn.Enemy.Name, Outside = !room.Rect.Contains(at),
                        Color = spawn.Enemy.Race != null ? RaceAsset.ColorOf(spawn.Enemy.Race) : NoRace,
                    };
                    (spawn.Enemy.Boss != null ? picture.Bosses : picture.Spawns).Add(mark);
                }
                foreach (var feature in definition.Rooms[i].Features)
                {
                    var at = sketch.InRoom(i, feature.Offset);
                    var (w, d) = definition.Rooms[i].Turned ? (feature.Depth, feature.Width) : (feature.Width, feature.Depth);
                    picture.Features.Add(new FeatureMark { Kind = feature.Kind, At = at, Radius = feature.Radius, Rect = new RoomRect(at.X - w / 2f, at.X + w / 2f, at.Z - d / 2f, at.Z + d / 2f) });
                }
                if (definition.Rooms[i].HasCheckpoint) picture.Checkpoints.Add(room.Rect.Nearest(sketch.InRoom(i, definition.Rooms[i].CheckpointOffset)));
            }

            var first = picture.Rooms[0];
            if (first.Placed) picture.Entrance = new Vec3(first.Rect.Centre.X, 0f, first.Rect.MinZ + Mathf.Min(2f, (first.Rect.MaxZ - first.Rect.MinZ) / 2f));
            return picture;
        }

        /// <summary>Rooms the layout could not place, in a row below the rest, so they can still be seen and clicked.</summary>
        private void LineUpUnplaced(GateDefinition definition)
        {
            var placed = Rooms.Where(r => r.Placed).ToList();
            var x = placed.Count > 0 ? placed.Min(r => r.Rect.MinX) : 0f;
            var top = placed.Count > 0 ? placed.Min(r => r.Rect.MinZ) - UnplacedGap : 0f;
            foreach (var room in Rooms.Where(r => !r.Placed))
            {
                var (w, l) = definition.Rooms[room.Index].Footprint;
                room.Rect = new RoomRect(x, x + w, top - l, top);
                x += w + 2f;
            }
        }
    }
}
