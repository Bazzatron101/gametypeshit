using System.Collections.Generic;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// A castle's curtain wall (ticket 88): an eight-sided ring of stone round the keep and the town inside it, with a
    /// tower at every corner and another along any long run, and a gatehouse wherever a road or a main street meets
    /// it. The wall closes the ring however the ground lies (each piece stands on its own ground), and its footprints
    /// block, so the only ways in are the gates; each gate is two towers with the road running between them and a
    /// lintel overhead. The pieces keep clear of the roads, so a road is never cut. Laid out at bake time; the same
    /// every time for the same land.
    /// </summary>
    public static class CastleWalls
    {
        public const string Segment = "wall-segment", Tower = "wall-tower", GateTower = "gate-tower", Arch = "gate-arch";

        public static readonly string[] Roles = { Segment, Tower, GateTower, Arch };

        public static bool IsWall(string role)
        {
            foreach (var r in Roles) if (r == role) return true;
            return false;
        }

        /// <summary>How far out the wall stands, as a share of the castle's reach: the keep's town inside, cottages between it and the edge.</summary>
        public const float WallShare = 0.76f;

        public const float Thickness = 3f, SegmentLength = 6f, TowerSize = 6f;

        /// <summary>Sides of the ring.</summary>
        public const int CornerCount = 8;

        /// <summary>The longest run of wall without a tower on it, in metres.</summary>
        public const float LongRun = 24f;

        /// <summary>Half the clear way through a gate, at least, in metres.</summary>
        public const float MinGateHalfGap = 3.6f;

        public static float RadiusFor(float reach) => reach * WallShare;

        public readonly struct Gate
        {
            public readonly Vector2 At;
            public readonly float HalfGap;
            public Gate(Vector2 at, float halfGap) { At = at; HalfGap = halfGap; }
        }

        public sealed class Result
        {
            public readonly List<TradeGrounds.Piece> Pieces = new List<TradeGrounds.Piece>();
            public readonly List<Gate> Gates = new List<Gate>();
            public float Radius;
        }

        public static Result Plan(TownPlanner.Site site, TownPlanner.Layout town, IReadOnlyList<TownPlanner.Kind> kinds)
        {
            var result = new Result();
            if (site.WallRadius <= 0f) return result;
            var radius = site.WallRadius;
            result.Radius = radius;
            var segment = First(kinds, Segment);
            var tower = First(kinds, Tower);
            var gateTower = First(kinds, GateTower);
            var arch = First(kinds, Arch);
            if (!segment.HasValue || !tower.HasValue || !gateTower.HasValue) return result;

            var gateAngles = FindGates(site, town, radius, result.Gates);
            var phase = BestPhase(gateAngles);
            var corners = new Vector2[CornerCount];
            for (var i = 0; i < corners.Length; i++)
            {
                var a = phase + i * 2f * Mathf.PI / CornerCount;
                corners[i] = site.Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }

            var towerHalf = tower.Value.Footprint.x / 2f;
            var onTheWall = new Vector2?[result.Gates.Count]; // where each gate really stands: on a flat side, a little inside the circle
            for (var i = 0; i < corners.Length; i++)
            {
                var from = corners[i];
                var to = corners[(i + 1) % corners.Length];
                var length = (to - from).magnitude;
                var d = (to - from) / length;
                var outward = new Vector2(d.y, -d.x);
                var yaw = Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg;

                Add(result, tower.Value.Id, Tower, from, yaw, tower.Value.Footprint);

                // The gates on this side, with the stretch each takes up, in metres along it.
                var blocked = new List<(float from, float to)>();
                for (var g = 0; g < result.Gates.Count; g++)
                {
                    var gate = result.Gates[g];
                    if (!RayHitsSide(site.Centre, gate.At - site.Centre, from, d, length, out var s)) continue;
                    var at = from + d * s;
                    onTheWall[g] = at;
                    var half = gate.HalfGap + gateTower.Value.Footprint.x;
                    blocked.Add((s - half, s + half));
                    var gateYaw = yaw;
                    foreach (var side in new[] { -1f, 1f })
                        Add(result, gateTower.Value.Id, GateTower, at + d * side * (gate.HalfGap + gateTower.Value.Footprint.x / 2f), gateYaw, gateTower.Value.Footprint);
                    if (arch.HasValue)
                        Add(result, arch.Value.Id, Arch, at, gateYaw, new Vector2(gate.HalfGap * 2f + gateTower.Value.Footprint.x, arch.Value.Footprint.y));
                }
                blocked.Sort((a, b) => a.from.CompareTo(b.from));

                // Wall in the stretches between the corner towers and the gates, with a tower along any long run.
                var start = towerHalf;
                foreach (var gap in blocked)
                {
                    Run(result, segment.Value, tower.Value, from, d, start, gap.from, yaw);
                    start = Mathf.Max(start, gap.to);
                }
                Run(result, segment.Value, tower.Value, from, d, start, length - towerHalf, yaw);
            }
            for (var g = 0; g < onTheWall.Length; g++)
                if (onTheWall[g].HasValue) result.Gates[g] = new Gate(onTheWall[g].Value, result.Gates[g].HalfGap);
            return result;
        }

        // --- Pieces -------------------------------------------------------------------------------------

        private static void Add(Result result, string id, string role, Vector2 at, float yaw, Vector2 footprint) =>
            result.Pieces.Add(new TradeGrounds.Piece(new TownPlanner.Placement(id, at, yaw, footprint), role));

        /// <summary>Fills the stretch from <paramref name="a"/> to <paramref name="b"/> along a side with wall, and a tower in the middle if it is long.</summary>
        private static void Run(Result result, TownPlanner.Kind segment, TownPlanner.Kind tower, Vector2 origin, Vector2 dir, float a, float b, float yaw)
        {
            var length = b - a;
            if (length < 0.5f) return;
            if (length > LongRun)
            {
                var middle = (a + b) / 2f;
                Add(result, tower.Id, Tower, origin + dir * middle, yaw, tower.Footprint);
                Run(result, segment, tower, origin, dir, a, middle - tower.Footprint.x / 2f, yaw);
                Run(result, segment, tower, origin, dir, middle + tower.Footprint.x / 2f, b, yaw);
                return;
            }
            var n = Mathf.Max(1, Mathf.CeilToInt(length / SegmentLength));
            var each = length / n;
            for (var i = 0; i < n; i++)
                Add(result, segment.Id, Segment, origin + dir * (a + (i + 0.5f) * each), yaw, new Vector2(each + 0.05f, segment.Footprint.y)); // a hair over, so no crack shows
        }

        // --- Gates ---------------------------------------------------------------------------------------

        /// <summary>Gates where roads cross the ring, and where main streets meet it (they were laid along the roads that reach the place).</summary>
        private static List<float> FindGates(TownPlanner.Site site, TownPlanner.Layout town, float radius, List<Gate> gates)
        {
            var angles = new List<float>();
            void AddGate(float angle, float halfGap)
            {
                foreach (var existing in angles)
                    if (Mathf.Abs(Mathf.DeltaAngle(existing * Mathf.Rad2Deg, angle * Mathf.Rad2Deg)) < 9f) return;
                angles.Add(angle);
                gates.Add(new Gate(site.Centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, halfGap));
            }

            if (site.DistanceToRoad != null)
            {
                const int samples = 360;
                var wet = new bool[samples];
                for (var i = 0; i < samples; i++)
                {
                    var a = i * 2f * Mathf.PI / samples;
                    var p = site.Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                    wet[i] = site.DistanceToRoad(p.x, p.y) <= 0.5f;
                }
                var start = System.Array.IndexOf(wet, false);
                if (start >= 0)
                {
                    var runFrom = -1;
                    for (var k = 1; k <= samples; k++)
                    {
                        var i = (start + k) % samples;
                        if (wet[i] && runFrom < 0) runFrom = k;
                        if ((!wet[i] || k == samples) && runFrom >= 0)
                        {
                            var runLength = k - runFrom;
                            var middle = (start + (runFrom + k - 1) / 2f) % samples;
                            var width = runLength * 2f * Mathf.PI * radius / samples;
                            AddGate(middle * 2f * Mathf.PI / samples, Mathf.Max(MinGateHalfGap, width / 2f + 0.8f));
                            runFrom = -1;
                        }
                    }
                }
            }
            foreach (var street in town.Streets)
            {
                if (!street.Main) continue;
                var d = street.To - street.From;
                if (d.sqrMagnitude < 1e-4f) continue;
                AddGate(Mathf.Atan2(d.y, d.x), Mathf.Max(MinGateHalfGap, street.HalfWidth + 0.6f));
            }
            return angles;
        }

        /// <summary>The ring's turn (radians) that keeps its corners furthest from every gate, so no gate lands on a corner tower.</summary>
        private static float BestPhase(List<float> gateAngles)
        {
            var best = 0f;
            var bestClearance = -1f;
            const int tries = 30;
            var step = 2f * Mathf.PI / CornerCount;
            for (var t = 0; t < tries; t++)
            {
                var phase = t * step / tries;
                var clearance = float.MaxValue;
                foreach (var g in gateAngles)
                    for (var i = 0; i < CornerCount; i++)
                        clearance = Mathf.Min(clearance, Mathf.Abs(Mathf.DeltaAngle((phase + i * step) * Mathf.Rad2Deg, g * Mathf.Rad2Deg)));
                if (clearance > bestClearance) { bestClearance = clearance; best = phase; }
            }
            return best;
        }

        /// <summary>Where the ray from the centre along <paramref name="ray"/> meets the side starting at <paramref name="from"/> along <paramref name="d"/>: metres along the side.</summary>
        private static bool RayHitsSide(Vector2 centre, Vector2 ray, Vector2 from, Vector2 d, float length, out float along)
        {
            along = 0f;
            var cross = ray.x * d.y - ray.y * d.x;
            if (Mathf.Abs(cross) < 1e-5f) return false;
            var w = from - centre;
            var t = (w.x * d.y - w.y * d.x) / cross; // along the ray
            var s = (w.x * ray.y - w.y * ray.x) / cross; // along the side
            if (t <= 0f || s < 0f || s > length) return false;
            along = s;
            return true;
        }

        private static TownPlanner.Kind? First(IReadOnlyList<TownPlanner.Kind> kinds, string role)
        {
            foreach (var k in kinds) if (k.Role == role) return k;
            return null;
        }
    }
}
