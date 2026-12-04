using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Simulation
{
    /// <summary>Something wrong with a gate's shape (ticket 73), and the rooms it is about (by number; none for the whole gate).</summary>
    public readonly struct GateProblem
    {
        public readonly string Message;
        public readonly IReadOnlyList<int> Rooms;

        public GateProblem(string message, params int[] rooms)
        {
            Message = message;
            Rooms = rooms ?? new int[0];
        }

        public override string ToString() => Message;
    }

    /// <summary>
    /// A gate laid out as far as it will go, for drawing it while it is being edited (ticket 74): the rooms that could be
    /// placed, the doorways that line up, and every problem the content check finds. A broken gate still sketches.
    /// </summary>
    public sealed class GateSketch
    {
        private readonly GateDefinition _definition;

        internal GateSketch(GateDefinition definition, RoomRect?[] rooms, List<GateDoorway> doorways, List<GateProblem> problems)
        {
            _definition = definition;
            Rooms = rooms;
            Doorways = doorways;
            Problems = problems;
        }

        /// <summary>Per room, where it is; null for a room that could not be placed (not reached from the entrance).</summary>
        public IReadOnlyList<RoomRect?> Rooms { get; }

        public IReadOnlyList<GateDoorway> Doorways { get; }

        /// <summary>Everything <see cref="GateCheck"/> finds.</summary>
        public IReadOnlyList<GateProblem> Problems { get; }

        /// <summary>Where a place given from a placed room's centre is, turned with the room (as <see cref="GateLayout.InRoom"/>, not kept on its floor).</summary>
        public Vec3 InRoom(int room, Vec3 offsetFromCentre) =>
            Rooms[room].Value.Centre + GateLayout.Turn(_definition.Rooms[room].Turned, offsetFromCentre);
    }

    /// <summary>A way between two placed rooms: the floor that joins them, and where to aim to go through it.</summary>
    public readonly struct GateDoorway
    {
        /// <summary>The two rooms it joins, by number.</summary>
        public readonly int A, B;

        /// <summary>The side of <see cref="A"/> it is in.</summary>
        public readonly RoomSide SideOfA;

        /// <summary>
        /// The floor across the wall between the rooms. In a straight-line gate the rooms touch, so it has no depth:
        /// it is just the stretch of their shared edge that is open.
        /// </summary>
        public readonly RoomRect Floor;

        public GateDoorway(int a, int b, RoomSide sideOfA, RoomRect floor)
        {
            A = a;
            B = b;
            SideOfA = sideOfA;
            Floor = floor;
        }

        public Vec3 Centre => Floor.Centre;

        /// <summary>The room on the other side from <paramref name="room"/>.</summary>
        public int Other(int room) => room == A ? B : A;

        /// <summary>Which side of <paramref name="room"/> (one of its two rooms) it is in.</summary>
        public RoomSide SideOf(int room) => room == A ? SideOfA : GateLayout.Opposite(SideOfA);
    }

    /// <summary>
    /// Where a gate's rooms, doorways, checkpoints and entrance are in the world: worked out once from its
    /// definition, the same on every machine.
    /// <list type="bullet">
    /// <item>A gate with no doorways is the straight line of ADR 0006: rooms end to end along +Z, centred on X = 0.</item>
    /// <item>A gate with doorways is placed on a grid (ticket 73): the entrance first, at the origin facing +Z, then
    /// outwards along its doorways, each room set <see cref="WallThickness"/> beyond the side its doorway is in.
    /// Rooms that touch only through doorways keep a wall between them, so a doorway is the only way through.
    /// A doorway between two rooms already placed (a loop) must line up with them.</item>
    /// </list>
    /// </summary>
    public sealed partial class GateLayout
    {
        /// <summary>How far inside the first room the party appears.</summary>
        private const float EntranceInset = 2f;

        /// <summary>The wall between neighbouring rooms in a gate with doorways; a doorway's floor crosses it.</summary>
        public const float WallThickness = 1f;

        public const float DefaultDoorwayWidth = 3f;

        /// <summary>The narrowest way through anyone can use.</summary>
        public const float MinDoorwayWidth = 1f;

        /// <summary>How far into a room to aim when going through a doorway, so the way is round the wall's end, not into it.</summary>
        private const float ApproachDepth = 0.75f;

        private const float Tolerance = 1e-3f;

        private readonly GateDefinition _definition;
        private readonly List<int>[] _doorwaysOf;

        public IReadOnlyList<RoomRect> Rooms { get; }

        /// <summary>Every way between rooms. In a straight-line gate, one between each room and the next.</summary>
        public IReadOnlyList<GateDoorway> Doorways { get; }

        /// <summary>
        /// Ordered from the entrance outwards (by the fewest doorways from the entrance, then by room number): a
        /// checkpoint's index here is its number everywhere else, and the latest checkpoint is the furthest one reached.
        /// </summary>
        public IReadOnlyList<CheckpointPlace> Checkpoints { get; }

        public Vec3 Entrance { get; }

        /// <summary>True for a gate with no doorways: the straight line of ADR 0006.</summary>
        public bool IsStraightLine { get; }

        /// <summary>The rooms' and doorways' floors as ground (ticket 37): flat, and walled round the outside.</summary>
        public FloorGround Ground { get; }

        /// <summary>The rooms' features placed in the world (ticket 76): pillars, traps, chests, ledges and stairs, in room order.</summary>
        public IReadOnlyList<PlacedFeature> Features { get; }

        /// <summary>Per room: how many doorways from the entrance.</summary>
        public IReadOnlyList<int> Steps { get; }

        /// <exception cref="ArgumentException">The gate cannot be laid out; the message lists every reason (see <see cref="Problems"/>).</exception>
        public GateLayout(GateDefinition definition)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            var problems = new List<GateProblem>();
            var placed = Place(definition, problems, out var doorways);
            if (problems.Count > 0) throw new ArgumentException($"Gate '{definition.Id}' cannot be laid out: {string.Join("; ", problems.Select(p => p.Message))}.", nameof(definition));

            IsStraightLine = definition.Doorways.Count == 0;
            Rooms = placed.Select(r => r.Value).ToList();
            Doorways = doorways;
            _doorwaysOf = Enumerable.Range(0, Rooms.Count).Select(_ => new List<int>()).ToArray();
            for (var d = 0; d < doorways.Count; d++)
            {
                _doorwaysOf[doorways[d].A].Add(d);
                _doorwaysOf[doorways[d].B].Add(d);
            }
            Steps = StepsFrom(0);

            var checkpoints = new List<CheckpointPlace>();
            for (var i = 0; i < definition.Rooms.Count; i++)
            {
                var room = definition.Rooms[i];
                if (room.HasCheckpoint) checkpoints.Add(new CheckpointPlace(i, InRoom(i, room.CheckpointOffset)));
            }
            Checkpoints = checkpoints.OrderBy(c => Steps[c.Room]).ThenBy(c => c.Room).ToList(); // a stable order: the same everywhere

            BuildFloors(definition, doorways);
            var floorRects = Floors.Where(f => !f.IsRound).SelectMany(f => f.Rects)
                .Concat(Aprons)
                .Concat(doorways.Where(d => d.Floor.MaxX - d.Floor.MinX > Tolerance && d.Floor.MaxZ - d.Floor.MinZ > Tolerance).Select(d => d.Floor)).ToList();
            Ground = new FloorGround(floorRects, Floors.Where(f => f.IsRound).Select(f => (f.Centre, f.Radius)).ToList());
            var features = new List<PlacedFeature>();
            for (var room = 0; room < definition.Rooms.Count; room++)
            {
                var def = definition.Rooms[room];
                for (var index = 0; index < def.Features.Count; index++)
                {
                    var feature = def.Features[index];
                    var at = Rooms[room].Centre + Turn(def.Turned, feature.Offset);
                    var (w, d) = def.Turned ? (feature.Depth, feature.Width) : (feature.Width, feature.Depth);
                    var rect = new RoomRect(at.X - w / 2f, at.X + w / 2f, at.Z - d / 2f, at.Z + d / 2f);
                    var toward = TurnSide(def.Turned, feature.RiseToward);
                    features.Add(new PlacedFeature(room, index, feature, at, rect, toward));
                    if (feature.Kind == RoomFeatureKind.Cover) Ground.Pillars.Add((at, feature.Radius));
                    else if (feature.Kind == RoomFeatureKind.Ledge) Ground.Rises.Add(new GroundRise(rect, feature.Height, null));
                    else if (feature.Kind == RoomFeatureKind.Stairs) Ground.Rises.Add(new GroundRise(rect, feature.Height, toward));
                }
            }
            Features = features;
            var first = Rooms[0];
            Entrance = new Vec3(first.Centre.X, 0f, first.MinZ + Math.Min(EntranceInset, (first.MaxZ - first.MinZ) / 2f));
        }

        /// <summary>
        /// Why <paramref name="definition"/> cannot be laid out, for the content check: rooms that overlap or touch
        /// without a doorway, doorways that lead nowhere or do not line up, rooms that cannot be reached. Empty when
        /// it can be.
        /// </summary>
        public static IReadOnlyList<string> Problems(GateDefinition definition) => Find(definition).Select(p => p.Message).ToList();

        /// <summary>As <see cref="Problems"/>, with the rooms each is about.</summary>
        public static List<GateProblem> Find(GateDefinition definition)
        {
            var problems = new List<GateProblem>();
            Place(definition, problems, out _);
            return problems;
        }

        /// <summary>The gate laid out as far as it will go, with every content check problem (ticket 74). Never throws for a broken gate.</summary>
        public static GateSketch Sketch(GateDefinition definition)
        {
            var problems = new List<GateProblem>();
            var placed = Place(definition, problems, out var doorways);
            GateCheck.AddRulesProblems(definition, problems);
            return new GateSketch(definition, placed, doorways, problems);
        }

        /// <summary>A side turned with its room: a quarter turn clockwise seen from above sends north to east, east to south, south to west, west to north.</summary>
        internal static RoomSide TurnSide(bool turned, RoomSide side) => !turned ? side : (RoomSide)(((int)side + 1) % 4);

        /// <summary>A place given from a room's centre, turned with the room (a quarter turn clockwise seen from above).</summary>
        internal static Vec3 Turn(bool turned, Vec3 offset) => turned ? new Vec3(offset.Z, offset.Y, -offset.X) : offset;

        /// <summary>
        /// A place given from <paramref name="room"/>'s centre (a spawn, a checkpoint, a raid's crystal), in the world: turned
        /// with the room, and kept on its floor.
        /// </summary>
        public Vec3 InRoom(int room, Vec3 offsetFromCentre)
        {
            var rect = Rooms[room];
            return rect.Nearest(rect.Centre + Turn(_definition.Rooms[room].Turned, offsetFromCentre));
        }

        /// <summary>
        /// The nearest point that is on the gate's floor: <paramref name="p"/> itself when it is on it. Walls only
        /// push out, so this is what makes them.
        /// </summary>
        public Vec3 Confine(Vec3 p) => Ground.Nearest(p);

        /// <summary>The room <paramref name="p"/> stands in, or, in a doorway or off the floor, the room nearest to it.</summary>
        public int RoomAt(Vec3 p)
        {
            var best = 0;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < Rooms.Count; i++)
            {
                if (Rooms[i].Contains(p)) return i;
                var distance = Flat(Rooms[i].Nearest(p) - p);
                if (distance >= bestDistance) continue;
                best = i;
                bestDistance = distance;
            }
            return best;
        }

        /// <summary>
        /// Where to head next, going from <paramref name="from"/> to <paramref name="to"/> through the gate's doorways: <paramref name="to"/>
        /// itself in the same room or in plain sight, else the next doorway on the way with the fewest doorways. A
        /// straight-line gate always says <paramref name="to"/> (its walls slide anyone round, as before ticket 73). The
        /// same answer on every machine.
        /// </summary>
        public Vec3 NextWaypoint(Vec3 from, Vec3 to)
        {
            if (IsStraightLine) return RoundCover(from, to);
            var start = RoomAt(from);
            var goal = RoomAt(to);
            if (start == goal) return RoundCover(from, to);
            if (GroundPath.IsClear(Ground, from, to)) return to;

            var route = Route(start, goal);
            if (route == null) return to;
            var doorway = Doorways[route.Value.doorway];
            var next = route.Value.next;
            var beyond = Approach(doorway, next);
            if (doorway.Floor.Contains(from) || GroundPath.IsClear(Ground, from, beyond)) return beyond;
            return RoundCover(from, Approach(doorway, start));
        }

        /// <summary>
        /// <paramref name="to"/> when the line to it is clear, else the first corner of a planned way round the cover (ticket 159) in the room;
        /// a small search, a pure function of the layout, so every machine plans the same way. Rooms with no cover never search.
        /// </summary>
        private Vec3 RoundCover(Vec3 from, Vec3 to)
        {
            if (Ground.Pillars.Count == 0 || GroundPath.IsClear(Ground, from, to)) return to;
            return GroundPath.NextWaypoint(Ground, from, to, 1.5f, 20f, 4000, clearance: 0.7f);
        }

        /// <summary>A point just inside <paramref name="room"/>, square in front of <paramref name="doorway"/>.</summary>
        private Vec3 Approach(GateDoorway doorway, int room)
        {
            var c = doorway.Centre;
            var r = Rooms[room];
            switch (doorway.SideOf(room))
            {
                case RoomSide.North: return new Vec3(c.X, 0f, r.MaxZ - ApproachDepth);
                case RoomSide.South: return new Vec3(c.X, 0f, r.MinZ + ApproachDepth);
                case RoomSide.East: return new Vec3(r.MaxX - ApproachDepth, 0f, c.Z);
                default: return new Vec3(r.MinX + ApproachDepth, 0f, c.Z);
            }
        }

        /// <summary>The first doorway and room on a way from <paramref name="start"/> to <paramref name="goal"/> with the fewest doorways; null when there is none.</summary>
        private (int doorway, int next)? Route(int start, int goal)
        {
            var steps = StepsFrom(goal); // walking back from the goal: each room's distance to it
            if (steps[start] < 0) return null;
            foreach (var d in _doorwaysOf[start]) // in a fixed order, so ties go the same way everywhere
            {
                var next = Doorways[d].Other(start);
                if (steps[next] == steps[start] - 1) return (d, next);
            }
            return null;
        }

        /// <summary>Per room, how many doorways from <paramref name="origin"/> (-1: cannot be reached).</summary>
        private int[] StepsFrom(int origin)
        {
            var steps = Enumerable.Repeat(-1, Rooms.Count).ToArray();
            steps[origin] = 0;
            var queue = new Queue<int>();
            queue.Enqueue(origin);
            while (queue.Count > 0)
            {
                var room = queue.Dequeue();
                foreach (var d in _doorwaysOf[room])
                {
                    var other = Doorways[d].Other(room);
                    if (steps[other] >= 0) continue;
                    steps[other] = steps[room] + 1;
                    queue.Enqueue(other);
                }
            }
            return steps;
        }

        /// <summary>How many doorways <paramref name="room"/> has: an end of the gate has one.</summary>
        public int DoorwayCount(int room) => _doorwaysOf[room].Count;

        // --- Placing --------------------------------------------------------------------------------

        private static RoomRect?[] Place(GateDefinition definition, List<GateProblem> problems, out List<GateDoorway> doorways)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            doorways = new List<GateDoorway>();
            var rooms = definition.Rooms;
            if (rooms.Count == 0)
            {
                problems.Add(new GateProblem("it has no rooms"));
                return new RoomRect?[0];
            }
            string Name(int i) => i >= 0 && i < rooms.Count && !string.IsNullOrEmpty(rooms[i].Label) ? $"'{rooms[i].Label}'" : $"room {i + 1}";

            var placed = new RoomRect?[rooms.Count];
            for (var i = 0; i < rooms.Count; i++)
                if (rooms[i].Width <= 0f || rooms[i].Length <= 0f) problems.Add(new GateProblem($"{Name(i)} has no floor", i));
            if (problems.Count > 0) return placed;

            if (definition.Doorways.Count == 0)
            {
                PlaceInALine(rooms, placed, doorways);
                AddShapeProblems(definition, placed, doorways, problems);
                return placed;
            }

            for (var d = 0; d < definition.Doorways.Count; d++)
            {
                var door = definition.Doorways[d];
                if (door.From < 0 || door.From >= rooms.Count || door.To < 0 || door.To >= rooms.Count)
                    problems.Add(new GateProblem($"a doorway on {Name(door.From)} leads nowhere", door.From));
                else if (door.From == door.To) problems.Add(new GateProblem($"a doorway on {Name(door.From)} leads back into it", door.From));
            }
            bool Usable(DoorwayDefinition door) => door.From >= 0 && door.From < rooms.Count && door.To >= 0 && door.To < rooms.Count && door.From != door.To;

            // Outwards from the entrance, one doorway at a time, in a fixed order.
            var (w0, l0) = rooms[0].Footprint;
            placed[0] = new RoomRect(-w0 / 2f, w0 / 2f, 0f, l0);
            var queue = new Queue<int>();
            queue.Enqueue(0);
            while (queue.Count > 0)
            {
                var room = queue.Dequeue();
                foreach (var door in definition.Doorways)
                {
                    if (!Usable(door) || (door.From != room && door.To != room)) continue;
                    var other = door.From == room ? door.To : door.From;
                    if (placed[other].HasValue) continue;
                    var side = door.From == room ? door.Side : Opposite(door.Side);
                    var shift = door.From == room ? door.Shift : -door.Shift;
                    placed[other] = Beside(placed[room].Value, side, shift, rooms[other].Footprint);
                    queue.Enqueue(other);
                }
            }
            for (var i = 0; i < rooms.Count; i++)
                if (!placed[i].HasValue) problems.Add(new GateProblem($"{Name(i)} cannot be reached from the entrance", i));

            // Every doorway, the ones that closed a loop too, must join two rooms that face each other across one wall.
            foreach (var door in definition.Doorways)
            {
                if (!Usable(door) || !placed[door.From].HasValue || !placed[door.To].HasValue) continue;
                var floor = DoorwayFloor(placed[door.From].Value, door.Side, placed[door.To].Value, door.Width);
                if (floor == null) problems.Add(new GateProblem($"the doorway from {Name(door.From)} to {Name(door.To)} does not line up: they do not face each other across one wall with {MinDoorwayWidth} m of wall in common", door.From, door.To));
                else doorways.Add(new GateDoorway(door.From, door.To, door.Side, floor.Value));
            }

            // Rooms closer than a wall's thickness would run into each other without a doorway.
            for (var i = 0; i < rooms.Count; i++)
            for (var j = i + 1; j < rooms.Count; j++)
            {
                if (!placed[i].HasValue || !placed[j].HasValue) continue;
                var a = placed[i].Value;
                var b = placed[j].Value;
                var apartX = Math.Max(a.MinX - b.MaxX, b.MinX - a.MaxX);
                var apartZ = Math.Max(a.MinZ - b.MaxZ, b.MinZ - a.MaxZ);
                if (Math.Max(apartX, apartZ) < WallThickness - Tolerance)
                    problems.Add(new GateProblem(apartX < 0f && apartZ < 0f ? $"{Name(i)} and {Name(j)} overlap" : $"{Name(i)} and {Name(j)} are too close: they need a {WallThickness} m wall between them", i, j));
            }
            AddShapeProblems(definition, placed, doorways, problems);
            return placed;
        }

        /// <summary>ADR 0006: end to end along +Z, centred on X = 0; each room opens onto the next across their shared edge.</summary>
        private static void PlaceInALine(List<RoomDefinition> rooms, RoomRect?[] placed, List<GateDoorway> doorways)
        {
            var z = 0f;
            for (var i = 0; i < rooms.Count; i++)
            {
                var (w, l) = rooms[i].Footprint;
                placed[i] = new RoomRect(-w / 2f, w / 2f, z, z + l);
                z += l;
                if (i == 0) continue;
                var a = placed[i - 1].Value;
                var b = placed[i].Value;
                doorways.Add(new GateDoorway(i - 1, i, RoomSide.North, new RoomRect(Math.Max(a.MinX, b.MinX), Math.Min(a.MaxX, b.MaxX), a.MaxZ, a.MaxZ)));
            }
        }

        /// <summary>A room of size <paramref name="footprint"/> one wall beyond <paramref name="side"/> of <paramref name="from"/>, its centre shifted along that side by <paramref name="shift"/>.</summary>
        private static RoomRect Beside(RoomRect from, RoomSide side, float shift, (float x, float z) footprint)
        {
            var (w, l) = footprint;
            var c = from.Centre;
            switch (side)
            {
                case RoomSide.North: return new RoomRect(c.X + shift - w / 2f, c.X + shift + w / 2f, from.MaxZ + WallThickness, from.MaxZ + WallThickness + l);
                case RoomSide.South: return new RoomRect(c.X + shift - w / 2f, c.X + shift + w / 2f, from.MinZ - WallThickness - l, from.MinZ - WallThickness);
                case RoomSide.East: return new RoomRect(from.MaxX + WallThickness, from.MaxX + WallThickness + w, c.Z + shift - l / 2f, c.Z + shift + l / 2f);
                default: return new RoomRect(from.MinX - WallThickness - w, from.MinX - WallThickness, c.Z + shift - l / 2f, c.Z + shift + l / 2f);
            }
        }

        /// <summary>
        /// The floor across the wall from <paramref name="side"/> of <paramref name="a"/> into <paramref name="b"/>, centred on the
        /// stretch of wall they share; null unless <paramref name="b"/> is exactly one wall beyond that side with enough wall in common.
        /// </summary>
        private static RoomRect? DoorwayFloor(RoomRect a, RoomSide side, RoomRect b, float width)
        {
            float gap, from, to;
            switch (side)
            {
                case RoomSide.North: gap = b.MinZ - a.MaxZ; from = Math.Max(a.MinX, b.MinX); to = Math.Min(a.MaxX, b.MaxX); break;
                case RoomSide.South: gap = a.MinZ - b.MaxZ; from = Math.Max(a.MinX, b.MinX); to = Math.Min(a.MaxX, b.MaxX); break;
                case RoomSide.East: gap = b.MinX - a.MaxX; from = Math.Max(a.MinZ, b.MinZ); to = Math.Min(a.MaxZ, b.MaxZ); break;
                default: gap = a.MinX - b.MaxX; from = Math.Max(a.MinZ, b.MinZ); to = Math.Min(a.MaxZ, b.MaxZ); break;
            }
            if (Math.Abs(gap - WallThickness) > Tolerance || to - from < MinDoorwayWidth - Tolerance) return null;
            var half = Math.Min(Math.Max(width, MinDoorwayWidth), to - from) / 2f;
            var mid = (from + to) / 2f;
            switch (side)
            {
                case RoomSide.North: return new RoomRect(mid - half, mid + half, a.MaxZ, b.MinZ);
                case RoomSide.South: return new RoomRect(mid - half, mid + half, b.MaxZ, a.MinZ);
                case RoomSide.East: return new RoomRect(a.MaxX, b.MinX, mid - half, mid + half);
                default: return new RoomRect(b.MaxX, a.MinX, mid - half, mid + half);
            }
        }

        public static RoomSide Opposite(RoomSide side) => (RoomSide)(((int)side + 2) % 4);

        private static float Flat(Vec3 v) => (float)Math.Sqrt(v.X * v.X + v.Z * v.Z);
    }

    /// <summary>
    /// The content check for a gate's shape (ticket 73): everything <see cref="GateLayout.Problems"/> finds, and a gate with
    /// no checkpoint, and a boss room that is not at an end (the last room of a straight line; a room with one doorway,
    /// not the entrance, otherwise). Empty for a sound gate.
    /// </summary>
    public static class GateCheck
    {
        public static IReadOnlyList<string> Problems(GateDefinition gate) => Find(gate).Select(p => p.Message).ToList();

        /// <summary>As <see cref="Problems"/>, with the rooms each is about.</summary>
        public static List<GateProblem> Find(GateDefinition gate)
        {
            var problems = GateLayout.Find(gate);
            AddRulesProblems(gate, problems);
            return problems;
        }

        /// <summary>The checks that are not about placing rooms: a checkpoint somewhere, and each boss room at an end.</summary>
        internal static void AddRulesProblems(GateDefinition gate, List<GateProblem> problems)
        {
            if (!gate.Rooms.Any(r => r.HasCheckpoint)) problems.Add(new GateProblem("it has no checkpoint"));
            SimulationWorld.AddFeatureProblems(gate, problems);
            for (var i = 0; i < gate.Rooms.Count; i++)
            {
                if (!gate.Rooms[i].Spawns.Any(s => s.Enemy.Boss != null)) continue;
                var name = string.IsNullOrEmpty(gate.Rooms[i].Label) ? $"room {i + 1}" : $"'{gate.Rooms[i].Label}'";
                var doorways = gate.Doorways.Count(d => d.From == i || d.To == i);
                var atAnEnd = gate.Doorways.Count == 0 ? i == gate.Rooms.Count - 1 : i != 0 && doorways == 1;
                if (!atAnEnd) problems.Add(new GateProblem($"the boss room {name} is not at an end: " + (gate.Doorways.Count == 0 ? "it must be the last room" : $"it has {doorways} doorways, and must have one"), i));
            }
        }
    }
}
