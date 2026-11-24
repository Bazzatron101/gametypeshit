using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>The shape of a room's floor (ticket 75). Its <see cref="RoomDefinition.Width"/> and <see cref="RoomDefinition.Length"/> are always the box round it.</summary>
    public enum RoomShape : byte
    {
        /// <summary>The whole box.</summary>
        Rectangle,

        /// <summary>A circle as wide as the box's shorter side, in its middle.</summary>
        Round,

        /// <summary>The union of <see cref="RoomDefinition.Parts"/>: an L-room, a hall with alcoves, a T-junction.</summary>
        Parts,
    }

    /// <summary>One rectangle of a room's floor (ticket 75), from the room's centre, before the room turns.</summary>
    public sealed class RoomPart
    {
        public Vec3 Offset { get; set; }
        public float Width { get; set; } = 4f;
        public float Length { get; set; } = 4f;
    }

    /// <summary>A room's floor in the world (ticket 75): rectangles, or a circle.</summary>
    public sealed class RoomFloor
    {
        public IReadOnlyList<RoomRect> Rects { get; }
        public bool IsRound { get; }
        public Vec3 Centre { get; }
        public float Radius { get; }

        public RoomFloor(IReadOnlyList<RoomRect> rects) { Rects = rects; }

        public RoomFloor(Vec3 centre, float radius)
        {
            Rects = Array.Empty<RoomRect>();
            IsRound = true;
            Centre = centre;
            Radius = radius;
        }

        public bool Contains(Vec3 p)
        {
            if (IsRound) { var dx = p.X - Centre.X; var dz = p.Z - Centre.Z; return dx * dx + dz * dz <= Radius * Radius; }
            foreach (var r in Rects) if (r.Contains(p)) return true;
            return false;
        }

        private const float Eps = 1e-3f;
        private const int RoundSides = 24;

        /// <summary>
        /// The walls round this floor as straight pieces, <c>(fromX, fromZ, toX, toZ)</c>: the outline of the rectangles' union (the edges that have floor
        /// on the other side are not walls), or a ring of short pieces for a circle.
        /// </summary>
        public List<(float x1, float z1, float x2, float z2)> Outline()
        {
            var walls = new List<(float, float, float, float)>();
            if (IsRound)
            {
                for (var i = 0; i < RoundSides; i++)
                {
                    var a = 2f * (float)Math.PI * i / RoundSides;
                    var b = 2f * (float)Math.PI * (i + 1) / RoundSides;
                    walls.Add((Centre.X + (float)Math.Cos(a) * Radius, Centre.Z + (float)Math.Sin(a) * Radius, Centre.X + (float)Math.Cos(b) * Radius, Centre.Z + (float)Math.Sin(b) * Radius));
                }
                return walls;
            }
            for (var i = 0; i < Rects.Count; i++)
            {
                var r = Rects[i];
                Edge(walls, i, true, r.MaxZ, r.MinX, r.MaxX, +1); // north
                Edge(walls, i, true, r.MinZ, r.MinX, r.MaxX, -1); // south
                Edge(walls, i, false, r.MaxX, r.MinZ, r.MaxZ, +1); // east
                Edge(walls, i, false, r.MinX, r.MinZ, r.MaxZ, -1); // west
            }
            return walls;
        }

        /// <summary>One edge of rectangle <paramref name="index"/>: the stretches of it with no floor just beyond.</summary>
        private void Edge(List<(float, float, float, float)> walls, int index, bool horizontal, float line, float from, float to, int outward)
        {
            var covered = new List<(float from, float to)>();
            for (var j = 0; j < Rects.Count; j++)
            {
                if (j == index) continue;
                var o = Rects[j];
                // Floor just beyond the edge, or another rectangle's edge already walling the same line (the earlier one draws it).
                var lineLow = horizontal ? o.MinZ : o.MinX;
                var lineHigh = horizontal ? o.MaxZ : o.MaxX;
                var beyond = line + outward * Eps;
                var across = beyond >= lineLow && beyond <= lineHigh;
                var sameEdge = j < index && Math.Abs((outward > 0 ? lineHigh : lineLow) - line) < Eps;
                if (!across && !sameEdge) continue;
                covered.Add(horizontal ? (o.MinX, o.MaxX) : (o.MinZ, o.MaxZ));
            }
            covered.Sort((a, b) => a.from.CompareTo(b.from));
            var start = from;
            foreach (var (cFrom, cTo) in covered)
            {
                if (cFrom > start + Eps) Piece(Math.Min(cFrom, to));
                start = Math.Max(start, cTo);
            }
            if (to > start + Eps) Piece(to);

            void Piece(float end)
            {
                if (end <= start + Eps) return;
                walls.Add(horizontal ? (start, line, end, line) : (line, start, line, end));
            }
        }
    }

    public sealed partial class GateLayout
    {
        /// <summary>Each room's floor in the world (ticket 75): the whole box for a rectangle room, the parts or the circle for another shape.</summary>
        public IReadOnlyList<RoomFloor> Floors { get; private set; }

        /// <summary>Floor strips just inside a round room at each doorway, so a circle's curve leaves no gap at the way in.</summary>
        public IReadOnlyList<RoomRect> Aprons { get; private set; }

        /// <summary>A room's floor given its definition and the box it was placed in.</summary>
        public static RoomFloor FloorOf(RoomDefinition def, RoomRect placed)
        {
            if (def.Shape == RoomShape.Round) return new RoomFloor(placed.Centre, Math.Min(placed.MaxX - placed.MinX, placed.MaxZ - placed.MinZ) / 2f);
            if (def.Shape != RoomShape.Parts || def.Parts.Count == 0) return new RoomFloor(new[] { placed });
            var rects = new List<RoomRect>();
            foreach (var part in def.Parts)
            {
                var at = placed.Centre + Turn(def.Turned, part.Offset);
                var (w, l) = def.Turned ? (part.Length, part.Width) : (part.Width, part.Length);
                rects.Add(new RoomRect(at.X - w / 2f, at.X + w / 2f, at.Z - l / 2f, at.Z + l / 2f));
            }
            return new RoomFloor(rects);
        }

        private void BuildFloors(GateDefinition definition, IReadOnlyList<GateDoorway> doorways)
        {
            var floors = new List<RoomFloor>();
            var aprons = new List<RoomRect>();
            for (var i = 0; i < definition.Rooms.Count; i++) floors.Add(FloorOf(definition.Rooms[i], Rooms[i]));
            foreach (var doorway in doorways)
            {
                foreach (var room in new[] { doorway.A, doorway.B })
                {
                    var floor = floors[room];
                    if (!floor.IsRound) continue;
                    var open = doorway.Floor;
                    var half = Math.Max(open.MaxX - open.MinX, open.MaxZ - open.MinZ) / 2f;
                    var r = floor.Radius;
                    var depth = (r - (float)Math.Sqrt(Math.Max(0f, r * r - half * half))) + 0.2f;
                    var box = Rooms[room];
                    switch (doorway.SideOf(room))
                    {
                        case RoomSide.North: aprons.Add(new RoomRect(open.MinX, open.MaxX, box.MaxZ - depth, box.MaxZ)); break;
                        case RoomSide.South: aprons.Add(new RoomRect(open.MinX, open.MaxX, box.MinZ, box.MinZ + depth)); break;
                        case RoomSide.East: aprons.Add(new RoomRect(box.MaxX - depth, box.MaxX, open.MinZ, open.MaxZ)); break;
                        default: aprons.Add(new RoomRect(box.MinX, box.MinX + depth, open.MinZ, open.MaxZ)); break;
                    }
                }
            }
            Floors = floors;
            Aprons = aprons;
        }

        /// <summary>
        /// The walls of a room as straight pieces (ticket 75): its floor's outline, with the doorways' openings cut out. For a rectangle room the view
        /// draws its four sides itself; this is for the other shapes.
        /// </summary>
        public List<(float x1, float z1, float x2, float z2)> WallPieces(int room)
        {
            var pieces = new List<(float x1, float z1, float x2, float z2)>();
            foreach (var wall in Floors[room].Outline())
            {
                var cuts = new List<(float from, float to)>();
                var horizontal = Math.Abs(wall.z1 - wall.z2) < 1e-3f;
                var vertical = Math.Abs(wall.x1 - wall.x2) < 1e-3f;
                foreach (var doorway in Doorways)
                {
                    if (doorway.A != room && doorway.B != room) continue;
                    var f = doorway.Floor;
                    if (horizontal && wall.z1 >= f.MinZ - 1e-3f && wall.z1 <= f.MaxZ + 1e-3f) cuts.Add((f.MinX, f.MaxX));
                    else if (vertical && wall.x1 >= f.MinX - 1e-3f && wall.x1 <= f.MaxX + 1e-3f) cuts.Add((f.MinZ, f.MaxZ));
                }
                if (cuts.Count == 0)
                {
                    var mid = new Vec3((wall.x1 + wall.x2) / 2f, 0f, (wall.z1 + wall.z2) / 2f);
                    if (!Aprons.Any(a => mid.X >= a.MinX - 0.05f && mid.X <= a.MaxX + 0.05f && mid.Z >= a.MinZ - 0.05f && mid.Z <= a.MaxZ + 0.05f)) pieces.Add(wall);
                    continue;
                }
                var axisFrom = horizontal ? Math.Min(wall.x1, wall.x2) : Math.Min(wall.z1, wall.z2);
                var axisTo = horizontal ? Math.Max(wall.x1, wall.x2) : Math.Max(wall.z1, wall.z2);
                cuts.Sort((a, b) => a.from.CompareTo(b.from));
                var start = axisFrom;
                foreach (var (cFrom, cTo) in cuts)
                {
                    if (cFrom > start + 1e-3f) Add(start, Math.Min(cFrom, axisTo));
                    start = Math.Max(start, cTo);
                }
                if (axisTo > start + 1e-3f) Add(start, axisTo);

                void Add(float a, float b)
                {
                    if (b <= a + 1e-3f) return;
                    pieces.Add(horizontal ? (a, wall.z1, b, wall.z1) : (wall.x1, a, wall.x1, b));
                }
            }
            return pieces;
        }

        /// <summary>The content check for shapes (ticket 75): parts inside the box, every doorway opening onto floor.</summary>
        internal static void AddShapeProblems(GateDefinition definition, RoomRect?[] placed, List<GateDoorway> doorways, List<GateProblem> problems)
        {
            string Name(int i) => !string.IsNullOrEmpty(definition.Rooms[i].Label) ? $"'{definition.Rooms[i].Label}'" : $"room {i + 1}";
            for (var i = 0; i < definition.Rooms.Count; i++)
            {
                var def = definition.Rooms[i];
                if (def.Shape == RoomShape.Parts && def.Parts.Count == 0) problems.Add(new GateProblem($"{Name(i)} is made of parts and has none", i));
                if (def.Shape != RoomShape.Parts) continue;
                var (fx, fz) = def.Footprint;
                foreach (var part in def.Parts)
                {
                    var o = Turn(def.Turned, part.Offset);
                    var (w, l) = def.Turned ? (part.Length, part.Width) : (part.Width, part.Length);
                    if (!(part.Width > 0f) || !(part.Length > 0f)) problems.Add(new GateProblem($"{Name(i)} has a part with no size", i));
                    else if (Math.Abs(o.X) + w / 2f > fx / 2f + Tolerance || Math.Abs(o.Z) + l / 2f > fz / 2f + Tolerance) problems.Add(new GateProblem($"{Name(i)} has a part that sticks out of its box", i));
                }
            }
            foreach (var doorway in doorways)
            {
                var open = doorway.Floor;
                foreach (var room in new[] { doorway.A, doorway.B })
                {
                    if (!placed[room].HasValue || definition.Rooms[room].Shape != RoomShape.Parts || definition.Rooms[room].Parts.Count == 0) continue;
                    var box = placed[room].Value;
                    var floor = FloorOf(definition.Rooms[room], box);
                    var side = doorway.SideOf(room);
                    var ends = side == RoomSide.North || side == RoomSide.South ? (open.MinX, open.MaxX) : (open.MinZ, open.MaxZ);
                    for (var step = 0; step <= 4; step++)
                    {
                        var along = ends.Item1 + (ends.Item2 - ends.Item1) * (0.02f + 0.96f * step / 4f);
                        var inset = 0.05f;
                        var at = side == RoomSide.North ? new Vec3(along, 0f, box.MaxZ - inset) : side == RoomSide.South ? new Vec3(along, 0f, box.MinZ + inset)
                            : side == RoomSide.East ? new Vec3(box.MaxX - inset, 0f, along) : new Vec3(box.MinX + inset, 0f, along);
                        if (floor.Contains(at)) continue;
                        problems.Add(new GateProblem($"the doorway into {Name(room)} opens onto bare wall: its floor is not there", room));
                        step = 99;
                    }
                }
            }
        }
    }
}
