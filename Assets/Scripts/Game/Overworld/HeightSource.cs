using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>What a <see cref="HeightStamp"/> does to the ground.</summary>
    public enum HeightStampKind
    {
        /// <summary>A rounded rise: <see cref="HeightStamp.Height"/> at the first point, falling to nothing at <see cref="HeightStamp.Radius"/>.</summary>
        Hill,

        /// <summary>A long rise along the points: <see cref="HeightStamp.Height"/> on the line, falling to nothing over <see cref="HeightStamp.Radius"/> either side. Steep when narrow.</summary>
        Ridge,

        /// <summary>A notch through high ground at the first point: nothing is higher than <see cref="HeightStamp.Height"/> within <see cref="HeightStamp.Radius"/>, easing back over <see cref="HeightStamp.Blend"/>.</summary>
        Pass,

        /// <summary>The sea, beyond the line from the first point to the second (on its right, walking along it): the ground drops <see cref="HeightStamp.Height"/> metres over <see cref="HeightStamp.Radius"/>, a shore.</summary>
        Sea,

        /// <summary>Levels the ground across the line through the points (a road), <see cref="HeightStamp.Radius"/> wide each side, easing back over <see cref="HeightStamp.Blend"/>.</summary>
        Flatten,

        /// <summary>Marks ground as climbable within <see cref="HeightStamp.Radius"/> of the line (ticket 36). Does not change the height.</summary>
        Climbable,

        /// <summary>
        /// A bridge along the line (ticket 45), <see cref="HeightStamp.Radius"/> wide each side. It leaves the ground
        /// as it is, so a river or the sea flows on under it (developer playtest, 2026-11-17); the bake turns it into
        /// a walkable deck above the water (<see cref="HunterSystem.Simulation.BridgeDeck"/>) and the scene draws it.
        /// </summary>
        Bridge,
    }

    /// <summary>One shape laid on the generated ground. Points are world X/Z.</summary>
    [Serializable]
    public sealed class HeightStamp
    {
        public string label;
        public HeightStampKind kind;
        public List<Vector2> points = new List<Vector2>();
        [Min(0f)] public float radius = 50f;
        public float height = 20f;
        [Min(0f)] public float blend = 10f;
        [Tooltip("Flatten only: the steepest the road may climb along its line (rise per metre run; 0 = it follows the ground). A steeper hillside is cut away and a dip filled, in steps up the slope, so the road can be walked (ticket 124).")]
        [Min(0f)] public float maxGrade;
    }

    /// <summary>
    /// Where the overworld's heights come from, before any hand edits (ticket 39): a base height, gentle
    /// noise, an optional painted heightmap the developer can trace from the reference map, and stamps
    /// (hills, ridges, passes, the sea, roads) laid on top in order. Pure maths, so tools and tests agree.
    /// </summary>
    [Serializable]
    public sealed class HeightSource
    {
        public float baseHeight = 10f;
        [Min(0f)] public float noiseAmplitude = 2f;
        [Min(1f)] public float noiseScale = 120f;
        public int noiseSeed = 1;

        [Tooltip("Optional: a greyscale heightmap painted or traced from the reference map, stretched over the whole area. Must be readable.")]
        public Texture2D paintedHeights;
        [Tooltip("Metres the painted map's white adds over its black")] public float paintedHeightScale = 60f;
        [Tooltip("Optional: rivers and lakes painted white on black, stretched over the whole area like the painted heights. Water even above sea level (a river high in the hills), except where a road crosses it. Must be readable.")]
        public Texture2D paintedWater;

        public List<HeightStamp> stamps = new List<HeightStamp>();

        /// <summary>The generated height at world (x, z), for an area from <paramref name="areaMin"/> spanning <paramref name="areaSize"/> (for the painted map).</summary>
        public float Sample(float x, float z, Vector2 areaMin, Vector2 areaSize)
        {
            Prepare();
            return SampleUpTo(x, z, areaMin, areaSize, stamps.Count);
        }

        /// <summary>
        /// For finding why ground is steep: the height before any levelling, then each square or road that levels (x, z) with its weight there
        /// and the level it pulls towards, in the order they apply.
        /// </summary>
        public List<(string label, float weight, float level)> ExplainLevelling(float x, float z, Vector2 areaMin, Vector2 areaSize)
        {
            Prepare();
            var result = new List<(string, float, float)> { ("ground", 1f, SampleWithoutRoads(x, z, areaMin, areaSize)) };
            for (var i = 0; i < stamps.Count; i++)
                if (Levels(i, x, z, areaMin, areaSize, out var weight, out var level)) result.Add((stamps[i].label, weight, level));
            return result;
        }

        /// <summary>The height with only the first <paramref name="count"/> stamps' levelling (squares and roads) applied: the ground a later road is graded on.</summary>
        private float SampleUpTo(float x, float z, Vector2 areaMin, Vector2 areaSize, int count)
        {
            var h = SampleWithoutRoads(x, z, areaMin, areaSize);

            // Roads level the finished hills across their width: the height on the road's centre line, at the nearest point.
            for (var i = 0; i < count; i++)
                if (Levels(i, x, z, areaMin, areaSize, out var weight, out var level)) h = Mathf.Lerp(h, level, weight);
            return h;
        }

        /// <summary>
        /// Whether levelling stamp <paramref name="i"/> (a town square or a road) reaches (x, z), how strongly, and the level it pulls towards:
        /// a graded road's own height at that point along it, otherwise the ground on its centre line.
        /// </summary>
        private bool Levels(int i, float x, float z, Vector2 areaMin, Vector2 areaSize, out float weight, out float level)
        {
            weight = 0f;
            level = float.NaN;
            var stamp = stamps[i];
            if (stamp == null || stamp.kind != HeightStampKind.Flatten || stamp.points == null || stamp.points.Count == 0 || !_bounds[i].Contains(x, z)) return false;
            var p = new Vector2(x, z);
            float d, arc = 0f;
            Vector2 nearest;
            if (_lines[i] != null) d = _lines[i].Nearest(p, out nearest, out arc); // a road: only the segments near this spot (ticket 124)
            else d = DistanceToLine(p, stamp.points, out nearest);
            weight = 1f - Smooth(stamp.radius, stamp.radius + Mathf.Max(stamp.blend, 0.01f), d);
            if (weight <= 0f) return false;
            if (stamp.maxGrade > 0f && _lines[i] != null) level = ProfileFor(i, areaMin, areaSize).At(arc);
            if (float.IsNaN(level)) level = SampleWithoutRoads(nearest.x, nearest.y, areaMin, areaSize);
            return true;
        }

        // --- Graded roads: cut and fill (ticket 124) ----------------------------------------------------

        private const float ProfileStep = 2f;

        /// <summary>The height along a graded road's centre line, every <see cref="ProfileStep"/> metres of its length.</summary>
        private sealed class Profile
        {
            public Vector2 Min, Size;
            public float Step;
            public float[] Heights;

            public float At(float arc)
            {
                var f = Mathf.Clamp(arc / Step, 0f, Heights.Length - 1);
                var i = Mathf.Min((int)f, Heights.Length - 2);
                return Mathf.Lerp(Heights[i], Heights[i + 1], f - i);
            }
        }

        [NonSerialized] private Profile[] _profiles;
        [NonSerialized] private readonly object _profileLock = new object();

        /// <summary>
        /// A graded road's profile, built once and then shared. Safe from several threads (the bake reads the heights on every core, ticket
        /// 153): a finished profile is published whole, and building one holds a lock, which a road built on earlier roads takes again.
        /// </summary>
        private Profile ProfileFor(int index, Vector2 areaMin, Vector2 areaSize)
        {
            var existing = System.Threading.Volatile.Read(ref _profiles[index]);
            if (existing != null && existing.Min == areaMin && existing.Size == areaSize) return existing;
            lock (_profileLock)
            {
                existing = _profiles[index];
                if (existing != null && existing.Min == areaMin && existing.Size == areaSize) return existing;
                var built = BuildProfile(index, areaMin, areaSize);
                System.Threading.Volatile.Write(ref _profiles[index], built);
                return built;
            }
        }

        /// <summary>
        /// The road's own height, every 2 m along it. It starts as the ground's (with the earlier squares and roads levelled); the steepest it may climb is the stamp's
        /// <see cref="HeightStamp.maxGrade"/>, so a steeper hillside is cut and a dip filled (the average of the highest and the lowest road that grade allows), and inside a
        /// town square it is the square's level, so a road meets the square without a step.
        /// </summary>
        private Profile BuildProfile(int index, Vector2 areaMin, Vector2 areaSize)
        {
            var road = stamps[index];
            var points = road.points;
            var length = 0f;
            for (var k = 1; k < points.Count; k++) length += Vector2.Distance(points[k - 1], points[k]);
            var n = Mathf.Max(2, Mathf.CeilToInt(length / ProfileStep) + 1);
            var step = length / (n - 1);
            var rise = road.maxGrade * step;

            var squares = new List<(Vector2 centre, float radius, float level)>();
            foreach (var other in stamps)
                if (other != null && other.kind == HeightStampKind.Flatten && other.points != null && other.points.Count == 1)
                    squares.Add((other.points[0], other.radius, SampleWithoutRoads(other.points[0].x, other.points[0].y, areaMin, areaSize)));

            var h = new float[n];
            var pin = new float[n];
            var pinned = new bool[n];
            var segment = 1;
            var segmentStart = 0f;
            for (var k = 0; k < n; k++)
            {
                var arc = k * step;
                while (segment < points.Count - 1 && arc > segmentStart + Vector2.Distance(points[segment - 1], points[segment]))
                {
                    segmentStart += Vector2.Distance(points[segment - 1], points[segment]);
                    segment++;
                }
                var run = Vector2.Distance(points[segment - 1], points[segment]);
                var at = Vector2.Lerp(points[segment - 1], points[segment], run < 1e-4f ? 0f : Mathf.Clamp01((arc - segmentStart) / run));
                // The ground as the stamps before this road left it: where it runs along an earlier road it finds that road's graded surface and
                // keeps it, so two roads side by side agree instead of standing a step between them (Agrigento's two roads out, ticket 124).
                h[k] = SampleUpTo(at.x, at.y, areaMin, areaSize, index);
                foreach (var s in squares)
                {
                    if ((at - s.centre).sqrMagnitude > s.radius * s.radius) continue;
                    pin[k] = s.level; pinned[k] = true;
                    break;
                }
            }

            // The ground, held inside the cones the squares' levels allow, so a pinned stretch comes out exactly at its square's level.
            var low = new float[n];
            var high = new float[n];
            for (var k = 0; k < n; k++) { low[k] = pinned[k] ? pin[k] : float.NegativeInfinity; high[k] = pinned[k] ? pin[k] : float.PositiveInfinity; }
            for (var k = 1; k < n; k++) { low[k] = Mathf.Max(low[k], low[k - 1] - rise); high[k] = Mathf.Min(high[k], high[k - 1] + rise); }
            for (var k = n - 2; k >= 0; k--) { low[k] = Mathf.Max(low[k], low[k + 1] - rise); high[k] = Mathf.Min(high[k], high[k + 1] + rise); }
            for (var k = 0; k < n; k++) h[k] = Mathf.Clamp(h[k], low[k], Mathf.Max(low[k], high[k]));

            var lowest = (float[])h.Clone();   // the highest road that grade allows under the ground, and the lowest above it
            var highest = (float[])h.Clone();
            for (var k = 1; k < n; k++) { lowest[k] = Mathf.Min(lowest[k], lowest[k - 1] + rise); highest[k] = Mathf.Max(highest[k], highest[k - 1] - rise); }
            for (var k = n - 2; k >= 0; k--) { lowest[k] = Mathf.Min(lowest[k], lowest[k + 1] + rise); highest[k] = Mathf.Max(highest[k], highest[k + 1] - rise); }
            for (var k = 0; k < n; k++) h[k] = (lowest[k] + highest[k]) * 0.5f;

            return new Profile { Min = areaMin, Size = areaSize, Step = step, Heights = h };
        }

        private float SampleWithoutRoads(float x, float z, Vector2 areaMin, Vector2 areaSize)
        {
            var h = baseHeight;
            if (noiseAmplitude > 0f)
                h += (Mathf.PerlinNoise(x / noiseScale + noiseSeed * 17.31f, z / noiseScale + noiseSeed * 5.77f) - 0.5f) * 2f * noiseAmplitude;
            if (_heightPixels != null)
            {
                var u = Mathf.Clamp01((x - areaMin.x) / areaSize.x);
                var v = Mathf.Clamp01((z - areaMin.y) / areaSize.y);
                h += _heightPixels.Bilinear(u, v) * paintedHeightScale;
            }

            for (var i = 0; i < stamps.Count; i++)
            {
                var stamp = stamps[i];
                if (stamp == null || stamp.points == null || stamp.points.Count == 0 || !_bounds[i].Contains(x, z)) continue;
                var p = new Vector2(x, z);
                switch (stamp.kind)
                {
                    case HeightStampKind.Hill:
                        h += stamp.height * Bump(Vector2.Distance(p, stamp.points[0]), stamp.radius);
                        break;
                    case HeightStampKind.Ridge:
                        h += stamp.height * Bump(DistanceToLine(p, stamp.points, out _), stamp.radius);
                        break;
                    case HeightStampKind.Pass:
                    {
                        var d = Vector2.Distance(p, stamp.points[0]);
                        var weight = 1f - Smooth(stamp.radius, stamp.radius + Mathf.Max(stamp.blend, 0.01f), d);
                        if (h > stamp.height) h = Mathf.Lerp(h, stamp.height, weight);
                        break;
                    }
                    case HeightStampKind.Bridge:
                        break; // a deck above the ground, not a bank: the water flows under it
                    case HeightStampKind.Sea:
                    {
                        if (stamp.points.Count < 2) break;
                        var a = stamp.points[0];
                        var dir = (stamp.points[1] - a).normalized;
                        var right = new Vector2(dir.y, -dir.x);
                        var beyond = Vector2.Dot(p - a, right); // metres out to sea
                        h -= stamp.height * Smooth(0f, Mathf.Max(stamp.radius, 0.01f), beyond);
                        break;
                    }
                }
            }
            return h;
        }

        /// <summary>
        /// Whether (x, z) is a river or lake on the painted water map (ticket 39). Under a bridge it stays water, so
        /// the river flows through; a road crossing it with no bridge is a ford, so it is not water there.
        /// </summary>
        public bool IsPaintedWater(float x, float z, Vector2 areaMin, Vector2 areaSize)
        {
            Prepare();
            if (_waterPixels == null) return false;
            var u = (x - areaMin.x) / areaSize.x;
            var v = (z - areaMin.y) / areaSize.y;
            if (u < 0f || u > 1f || v < 0f || v > 1f) return false;
            return _waterPixels.Bilinear(u, v) > 0.5f && (DistanceToRoad(x, z) > 0f || IsUnderBridge(x, z));
        }

        /// <summary>Whether (x, z) is under a bridge stamp's deck.</summary>
        public bool IsUnderBridge(float x, float z)
        {
            Prepare();
            for (var i = 0; i < stamps.Count; i++)
            {
                var stamp = stamps[i];
                if (stamp == null || stamp.kind != HeightStampKind.Bridge || stamp.points == null || stamp.points.Count < 2 || !_bounds[i].Contains(x, z)) continue;
                if (DistanceToLine(new Vector2(x, z), stamp.points, out _) <= stamp.radius) return true;
            }
            return false;
        }

        /// <summary>Whether (x, z) is inside a climbable stamp.</summary>
        public bool IsClimbable(float x, float z)
        {
            foreach (var stamp in stamps)
                if (stamp != null && stamp.kind == HeightStampKind.Climbable && stamp.points != null && stamp.points.Count > 0 &&
                    DistanceToLine(new Vector2(x, z), stamp.points, out _) <= stamp.radius)
                    return true;
            return false;
        }

        /// <summary>The distance from <paramref name="x"/>, <paramref name="z"/> to the nearest road's edge (a flatten or bridge stamp); infinity with none within reach.</summary>
        public float DistanceToRoad(float x, float z)
        {
            Prepare();
            return _roadGrid.DistanceToEdge(new Vector2(x, z)); // only the segments near (x, z) (ticket 124)
        }

        // --- Prepared once: stamp bounds and the painted maps' pixels -----------------------------------

        [NonSerialized] private bool _prepared;
        [NonSerialized] private Rect2[] _bounds;
        [NonSerialized] private SegmentGrid _roadGrid;
        [NonSerialized] private Pixels _heightPixels, _waterPixels;

        /// <summary>
        /// Forget what was prepared (stamp bounds, the painted maps' pixels). Call after changing stamps or
        /// maps in code; the tools call it before each generation and bake, so Inspector edits are seen.
        /// </summary>
        public void Refresh() => _prepared = false;

        /// <remarks>
        /// Reads the painted maps' textures, which only Unity's main thread may do: prepare there (any sample does it) before reading the
        /// heights from other threads, as the bake does (ticket 153). After that a sample only reads.
        /// </remarks>
        private void Prepare()
        {
            if (System.Threading.Volatile.Read(ref _prepared) && _bounds != null && _bounds.Length == stamps.Count) return;
            lock (_profileLock)
            {
                if (_prepared && _bounds != null && _bounds.Length == stamps.Count) return;
                PrepareNow();
                System.Threading.Volatile.Write(ref _prepared, true);
            }
        }

        private void PrepareNow()
        {
            _bounds = new Rect2[stamps.Count];
            for (var i = 0; i < stamps.Count; i++) _bounds[i] = Rect2.Around(stamps[i]);
            _profiles = new Profile[stamps.Count];
            _roadGrid = new SegmentGrid(stamps.Where(s => s != null && (s.kind == HeightStampKind.Flatten || s.kind == HeightStampKind.Bridge) && s.points != null && s.points.Count >= 2)
                .Select(s => ((IReadOnlyList<Vector2>)s.points, s.radius, Mathf.Max(s.blend, 0.01f) + 0.01f)));
            _lines = new LineIndex[stamps.Count];
            for (var i = 0; i < stamps.Count; i++)
            {
                var stamp = stamps[i];
                if (stamp != null && stamp.kind == HeightStampKind.Flatten && stamp.points != null && stamp.points.Count >= 2)
                    _lines[i] = new LineIndex(stamp.points, stamp.radius + Mathf.Max(stamp.blend, 0.01f) + ArcBlend);
            }
            _heightPixels = Pixels.From(paintedHeights);
            _waterPixels = Pixels.From(paintedWater);
        }

        /// <summary>Where a stamp can change anything (its points grown by its reach); the sea reaches everywhere.</summary>
        private readonly struct Rect2
        {
            private readonly float _minX, _minZ, _maxX, _maxZ;
            private Rect2(float minX, float minZ, float maxX, float maxZ) { _minX = minX; _minZ = minZ; _maxX = maxX; _maxZ = maxZ; }
            public bool Contains(float x, float z) => x >= _minX && x <= _maxX && z >= _minZ && z <= _maxZ;

            public static Rect2 Around(HeightStamp stamp)
            {
                if (stamp == null || stamp.points == null || stamp.points.Count == 0) return new Rect2(1, 1, 0, 0);
                if (stamp.kind == HeightStampKind.Sea) return new Rect2(float.NegativeInfinity, float.NegativeInfinity, float.PositiveInfinity, float.PositiveInfinity);
                var reach = stamp.radius + (stamp.kind == HeightStampKind.Pass || stamp.kind == HeightStampKind.Flatten || stamp.kind == HeightStampKind.Bridge ? Mathf.Max(stamp.blend, 0.01f) : 0f) + 0.01f;
                float minX = float.PositiveInfinity, minZ = float.PositiveInfinity, maxX = float.NegativeInfinity, maxZ = float.NegativeInfinity;
                foreach (var p in stamp.points)
                {
                    minX = Mathf.Min(minX, p.x); minZ = Mathf.Min(minZ, p.y);
                    maxX = Mathf.Max(maxX, p.x); maxZ = Mathf.Max(maxZ, p.y);
                }
                return new Rect2(minX - reach, minZ - reach, maxX + reach, maxZ + reach);
            }
        }

        /// <summary>
        /// A painted map's red channel, read once (a one-channel map such as R16 reports green and blue as 1),
        /// sampled like <see cref="Texture2D.GetPixelBilinear(float, float)"/> with clamped edges. Safe off the main thread.
        /// </summary>
        private sealed class Pixels
        {
            private readonly float[] _red;
            private readonly int _width, _height;

            private Pixels(float[] red, int width, int height) { _red = red; _width = width; _height = height; }

            public static Pixels From(Texture2D texture)
            {
                if (texture == null || !texture.isReadable) return null;
                var colours = texture.GetPixels();
                var red = new float[colours.Length];
                for (var i = 0; i < red.Length; i++) red[i] = colours[i].r;
                return new Pixels(red, texture.width, texture.height);
            }

            public float Bilinear(float u, float v)
            {
                var fx = Mathf.Clamp(u * _width - 0.5f, 0f, _width - 1);
                var fy = Mathf.Clamp(v * _height - 0.5f, 0f, _height - 1);
                var x0 = (int)fx; var y0 = (int)fy;
                var x1 = Math.Min(x0 + 1, _width - 1); var y1 = Math.Min(y0 + 1, _height - 1);
                var tx = fx - x0; var ty = fy - y0;
                var a = Mathf.Lerp(_red[y0 * _width + x0], _red[y0 * _width + x1], tx);
                var b = Mathf.Lerp(_red[y1 * _width + x0], _red[y1 * _width + x1], tx);
                return Mathf.Lerp(a, b, ty);
            }
        }

        /// <summary>1 at the centre, easing to 0 at <paramref name="radius"/>.</summary>
        private static float Bump(float distance, float radius) => radius <= 0f ? 0f : 1f - Smooth(0f, radius, distance);

        private static float Smooth(float from, float to, float value)
        {
            var t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        [NonSerialized] private LineIndex[] _lines;

        /// <summary>
        /// A road's segments filed by the 32 m squares they can reach (ticket 124). Nothing farther than a road's width and blend from it is
        /// changed by it, so a lookup only needs the segments filed under its square: a long road no longer means looking at thousands of
        /// segments for every point of the map.
        /// </summary>
        private sealed class LineIndex
        {
            private const float Cell = 32f;
            private readonly IReadOnlyList<Vector2> _points;
            private readonly float[] _arcAt;   // metres from the first point to each point
            private readonly Dictionary<long, int[]> _cells = new Dictionary<long, int[]>();

            public LineIndex(IReadOnlyList<Vector2> points, float reach)
            {
                _points = points;
                _arcAt = new float[points.Count];
                for (var i = 1; i < points.Count; i++) _arcAt[i] = _arcAt[i - 1] + Vector2.Distance(points[i - 1], points[i]);
                var lists = new Dictionary<long, List<int>>();
                for (var i = 1; i < points.Count; i++)
                {
                    var a = points[i - 1];
                    var b = points[i];
                    int x0 = CellOf(Mathf.Min(a.x, b.x) - reach), x1 = CellOf(Mathf.Max(a.x, b.x) + reach);
                    int z0 = CellOf(Mathf.Min(a.y, b.y) - reach), z1 = CellOf(Mathf.Max(a.y, b.y) + reach);
                    for (var cz = z0; cz <= z1; cz++)
                    for (var cx = x0; cx <= x1; cx++)
                    {
                        var key = Key(cx, cz);
                        if (!lists.TryGetValue(key, out var list)) lists[key] = list = new List<int>();
                        list.Add(i);
                    }
                }
                foreach (var pair in lists) _cells[pair.Key] = pair.Value.ToArray();
            }

            private static int CellOf(float v) => Mathf.FloorToInt(v / Cell);
            private static long Key(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;

            /// <summary>
            /// The distance to the road (infinite when it is out of reach), the nearest point, and how far along the road the point is. Off the
            /// line on the inside of a bend, the nearest point flips from one segment to the next and the distance along would jump, so the
            /// distances along of the segments within <see cref="ArcBlend"/> metres of the nearest, and within <see cref="ArcWindow"/> of it along
            /// the road, are blended by how near they are: a graded road's level is continuous across its width (a step stood beside South
            /// coast road out of Agrigento). A road coming back past the same spot later (a loop) is not blended with it.
            /// </summary>
            public float Nearest(Vector2 p, out Vector2 nearest, out float arc)
            {
                nearest = p;
                arc = 0f;
                if (!_cells.TryGetValue(Key(CellOf(p.x), CellOf(p.y)), out var segments)) return float.PositiveInfinity;
                var best = float.PositiveInfinity;
                foreach (var i in segments)
                {
                    var a = _points[i - 1];
                    var ab = _points[i] - a;
                    var t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    var q = a + ab * t;
                    var d = Vector2.Distance(p, q);
                    if (d < best) { best = d; nearest = q; arc = _arcAt[i - 1] + ab.magnitude * t; }
                }

                var weights = 0f;
                var sum = 0f;
                foreach (var i in segments)
                {
                    var a = _points[i - 1];
                    var ab = _points[i] - a;
                    var along = ab.sqrMagnitude < 1e-6f ? 0f : Vector2.Dot(p - a, ab) / ab.sqrMagnitude; // not clamped: in line with the next segment it agrees with it
                    var d = Vector2.Distance(p, a + ab * Mathf.Clamp01(along));
                    var w = 1f - (d - best) / ArcBlend;
                    var segmentArc = _arcAt[i - 1] + ab.magnitude * along;
                    if (w > 0f && Mathf.Abs(segmentArc - arc) <= ArcWindow) { weights += w; sum += w * segmentArc; }
                }
                if (weights > 0f) arc = sum / weights;
                return best;
            }
        }

        /// <summary>How much further than the nearest segment another may be and still share in the distance along (metres).</summary>
        private const float ArcBlend = 2f;

        /// <summary>How far along the road from the nearest point a segment's distance along may be and still be blended (metres).</summary>
        private const float ArcWindow = 10f;

        /// <summary>The distance from <paramref name="p"/> to the polyline through <paramref name="points"/> (a single point is a dot).</summary>
        public static float DistanceToLine(Vector2 p, IReadOnlyList<Vector2> points, out Vector2 nearest)
        {
            nearest = points[0];
            var best = Vector2.Distance(p, nearest);
            for (var i = 1; i < points.Count; i++)
            {
                var a = points[i - 1];
                var b = points[i];
                var ab = b - a;
                var t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                var q = a + ab * t;
                var d = Vector2.Distance(p, q);
                if (d >= best) continue;
                best = d;
                nearest = q;
            }
            return best;
        }
    }
}
