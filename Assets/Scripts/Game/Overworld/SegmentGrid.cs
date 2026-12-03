using System.Collections.Generic;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Lines' segments filed by the 32 m squares they come within <c>reach</c> of, for "how far is the nearest road's edge?" (ticket 124).
    /// Sicily's roads have about 22,000 points, and looking at all of them for every tree, rock and bake cell made a scene take nine minutes
    /// to start; a lookup now looks only at the segments filed under its square. Beyond a line's reach it answers infinity.
    /// Safe to read from several threads once built.
    /// </summary>
    public sealed class SegmentGrid
    {
        private const float Cell = 32f;
        private readonly List<(Vector2 a, Vector2 b, float width)> _segments = new List<(Vector2, Vector2, float)>();
        private readonly Dictionary<long, int[]> _cells = new Dictionary<long, int[]>();

        /// <param name="lines">Each line's points and its half-width (the distance is to its edge).</param>
        /// <param name="reach">How far past each line's edge a distance is still wanted, per line.</param>
        public SegmentGrid(IEnumerable<(IReadOnlyList<Vector2> points, float halfWidth, float reach)> lines)
        {
            var lists = new Dictionary<long, List<int>>();
            foreach (var (points, halfWidth, reach) in lines)
            {
                if (points == null || points.Count == 0) continue;
                var far = halfWidth + reach;
                for (var i = 0; i < Mathf.Max(1, points.Count - 1); i++)
                {
                    var a = points[i];
                    var b = points.Count > 1 ? points[i + 1] : a; // a single point is a dot
                    var index = _segments.Count;
                    _segments.Add((a, b, halfWidth));
                    int x0 = CellOf(Mathf.Min(a.x, b.x) - far), x1 = CellOf(Mathf.Max(a.x, b.x) + far);
                    int z0 = CellOf(Mathf.Min(a.y, b.y) - far), z1 = CellOf(Mathf.Max(a.y, b.y) + far);
                    for (var cz = z0; cz <= z1; cz++)
                    for (var cx = x0; cx <= x1; cx++)
                    {
                        var key = Key(cx, cz);
                        if (!lists.TryGetValue(key, out var list)) lists[key] = list = new List<int>();
                        list.Add(index);
                    }
                }
            }
            foreach (var pair in lists) _cells[pair.Key] = pair.Value.ToArray();
        }

        /// <summary>How far <paramref name="p"/> is outside the nearest line's width (0 or less on it); infinity when none is within reach.</summary>
        public float DistanceToEdge(Vector2 p)
        {
            if (!_cells.TryGetValue(Key(CellOf(p.x), CellOf(p.y)), out var near)) return float.PositiveInfinity;
            var best = float.PositiveInfinity;
            foreach (var i in near)
            {
                var (a, b, width) = _segments[i];
                var ab = b - a;
                var t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t) - width);
            }
            return best;
        }

        private static int CellOf(float v) => Mathf.FloorToInt(v / Cell);
        private static long Key(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
    }
}
