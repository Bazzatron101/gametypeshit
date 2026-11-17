using System.Collections.Generic;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// What a settlement's trade puts round it, outside its streets (ticket 85): a lumber place's stumps and log piles
    /// at the forest's edge; a mining place's mine in the nearest rock face, with spoil heaps beside it and a cart
    /// track running back towards the place; and, for any place by the water whatever its trade, docks out over the
    /// water with boats moored at them. Laid out at bake time, the same every time for the same land.
    /// </summary>
    public static class TradeGrounds
    {
        /// <summary>A piece standing round the place: where, and its height when it floats (a boat) rather than standing on the ground.</summary>
        public readonly struct Piece
        {
            public readonly TownPlanner.Placement Placement;
            public readonly float? Height;
            public readonly string Role;
            public Piece(TownPlanner.Placement placement, string role, float? height = null) { Placement = placement; Role = role; Height = height; }
        }

        public sealed class Result
        {
            public readonly List<Piece> Pieces = new List<Piece>();
            /// <summary>Docks: walkable decks from the shore out over the water, each point with its height.</summary>
            public readonly List<List<Vector3>> Docks = new List<List<Vector3>>();
            public const float DockHalfWidth = 1.6f;
        }

        /// <summary>How far round a place its trade's pieces may stand, in metres past its edge.</summary>
        public const float LumberReach = 70f, MineReach = 260f, WaterReach = 30f;

        /// <summary>How long a dock reaches out over the water, at most and at least, in metres.</summary>
        public const float DockLength = 18f, MinDockOverWater = 8f;

        /// <summary>Steepest the ground at a dock's land end may be, in degrees: well inside what can be walked.</summary>
        public const float MaxShoreDegrees = 25f;

        /// <summary>Steepest a mine's own floor may be, in metres of rise across it: it stands at the foot of the rock.</summary>
        public const float MineMaxRise = 3f;

        public static Result Plan(TownPlanner.Site site, SettlementTrade trade, IReadOnlyList<TownPlanner.Kind> kinds, TownPlanner.Layout town,
            TradeChooser.Land land, float seaLevel)
        {
            var result = new Result();
            var placed = new List<TownPlanner.Placement>(town.Buildings);
            switch (trade)
            {
                case SettlementTrade.Lumber:
                    PlanLumber(site, kinds, town, land, placed, result);
                    break;
                case SettlementTrade.Mining:
                    PlanMine(site, kinds, town, land, placed, result);
                    break;
            }
            PlanDocks(site, trade, kinds, town, land, seaLevel, placed, result);
            return result;
        }

        // --- Lumber ----------------------------------------------------------------------------------------------

        private static void PlanLumber(TownPlanner.Site site, IReadOnlyList<TownPlanner.Kind> kinds, TownPlanner.Layout town, TradeChooser.Land land,
            List<TownPlanner.Placement> placed, Result result)
        {
            if (land.IsForest == null) return;
            var stump = First(kinds, "stump");
            var logs = First(kinds, "log-pile");
            // The nearest forest: the direction the woodcutters go.
            if (!Nearest(site.Centre, site.Radius + 4f, site.Radius + LumberReach, (x, z) => land.IsForest(x, z) && Dry(site, land, x, z), out var edge)) return;
            var outer = Around(site, site.Radius + LumberReach);
            outer.Gap = 1f;
            var dir = (edge - site.Centre).normalized;
            var seed = (int)EnvironmentScatter.Hash(Mathf.RoundToInt(site.Centre.x), Mathf.RoundToInt(site.Centre.y), 85, 1);

            // Log piles between the place and the forest.
            if (logs.HasValue)
            {
                var put = 0;
                for (var i = 0; i < 12 && put < 2; i++)
                {
                    var side = new Vector2(-dir.y, dir.x) * ((i % 2 == 0 ? 1f : -1f) * (3f + 3f * (i / 2)));
                    var at = site.Centre + dir * (site.Radius + 3f + logs.Value.Footprint.y) + side;
                    var yaw = Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg;
                    if (TownPlanner.TryPut(outer, logs.Value, placed, town.Streets, at, yaw)) { result.Pieces.Add(new Piece(placed[placed.Count - 1], "log-pile")); put++; }
                }
            }
            // Felled stumps where the forest begins: a cleared strip at its edge.
            if (stump.HasValue)
            {
                var put = 0;
                for (var i = 0; i < 80 && put < 12; i++)
                {
                    var a = (EnvironmentScatter.Unit(EnvironmentScatter.Hash(seed, 2, i, 0)) - 0.5f) * 1.2f; // about ±35°
                    var d = (edge - site.Centre).magnitude - 4f + EnvironmentScatter.Unit(EnvironmentScatter.Hash(seed, 3, i, 0)) * 22f;
                    var way = Rotate(dir, a);
                    var at = site.Centre + way * d;
                    if (!land.IsForest(at.x, at.y) && i < 60) continue; // in the forest, or near it once the forest is scarce
                    var yaw = EnvironmentScatter.Unit(EnvironmentScatter.Hash(seed, 4, i, 0)) * 360f;
                    if (TownPlanner.TryPut(outer, stump.Value, placed, town.Streets, at, yaw)) { result.Pieces.Add(new Piece(placed[placed.Count - 1], "stump")); put++; }
                }
            }
        }

        // --- Mining ----------------------------------------------------------------------------------------------

        private static void PlanMine(TownPlanner.Site site, IReadOnlyList<TownPlanner.Kind> kinds, TownPlanner.Layout town, TradeChooser.Land land,
            List<TownPlanner.Placement> placed, Result result)
        {
            var mine = First(kinds, "mine");
            if (!mine.HasValue || land.HeightAt == null) return;
            var outer = Around(site, site.Radius + MineReach);
            outer.MaxRise = MineMaxRise;

            // Rock faces nearest first, one per direction: the mine goes in at the foot of the first that has room.
            var faces = new List<(float distance, Vector2 at)>();
            for (var k = 0; k < 120; k++)
            {
                var way = Rotate(Vector2.right, k * 2f * Mathf.PI / 120f);
                for (var d = site.Radius; d <= site.Radius + MineReach; d += 4f)
                {
                    var p = site.Centre + way * d;
                    if (land.IsWater != null && land.IsWater(p.x, p.y)) break; // not across the water
                    if (TradeChooser.IsRockFace(land, p.x, p.y)) { faces.Add((d, p)); break; }
                }
            }
            faces.Sort((a, b) => a.distance.CompareTo(b.distance));
            foreach (var (_, face) in faces)
            {
                var uphill = Uphill(land.HeightAt, face);
                if (uphill == Vector2.zero) continue;
                var door = -uphill; // the door looks out, away from the rock
                var yaw = Mathf.Atan2(door.x, door.y) * Mathf.Rad2Deg;
                for (var back = 0f; back <= 12f; back += 1f)
                {
                    var at = face + door * (back + mine.Value.Footprint.y / 2f);
                    if (!TownPlanner.TryPut(outer, mine.Value, placed, town.Streets, at, yaw)) continue;
                    result.Pieces.Add(new Piece(placed[placed.Count - 1], "mine"));
                    PlanMineYard(outer, site.Radius, kinds, town, land, placed, result, at, door, mine.Value.Footprint);
                    return;
                }
            }
        }

        /// <summary>Spoil heaps either side of the mine, and a cart track from its door back towards the place, with a cart on it.</summary>
        private static void PlanMineYard(TownPlanner.Site outer, float townRadius, IReadOnlyList<TownPlanner.Kind> kinds, TownPlanner.Layout town, TradeChooser.Land land,
            List<TownPlanner.Placement> placed, Result result, Vector2 mineAt, Vector2 door, Vector2 mineFootprint)
        {
            var right = new Vector2(door.y, -door.x);
            var spoil = First(kinds, "spoil");
            if (spoil.HasValue)
                foreach (var side in new[] { 1f, -1f })
                for (var shift = 0f; shift <= 6f; shift += 2f)
                {
                    var at = mineAt + right * side * (mineFootprint.x / 2f + spoil.Value.Footprint.x / 2f + 2f + shift) + door * 2f;
                    if (TownPlanner.TryPut(outer, spoil.Value, placed, town.Streets, at, Mathf.Atan2(door.x, door.y) * Mathf.Rad2Deg))
                    {
                        result.Pieces.Add(new Piece(placed[placed.Count - 1], "spoil"));
                        break;
                    }
                }

            var track = First(kinds, "track");
            if (!track.HasValue) return;
            var cart = First(kinds, "ore-cart");
            var start = mineAt + door * (mineFootprint.y / 2f + 0.6f);
            var toTown = outer.Centre - start;
            var along = toTown.magnitude > 1f ? toTown.normalized : door;
            // The track first leaves the door straight, then bends towards the place.
            var heading = door;
            var at2 = start;
            var pieces = new List<TownPlanner.Placement>();
            var length = track.Value.Footprint.y;
            for (var i = 0; i < 14; i++)
            {
                heading = Vector2.Lerp(heading, along, 0.35f).normalized;
                var centre = at2 + heading * (length / 2f);
                if ((centre - outer.Centre).magnitude < townRadius) break; // back at the place's edge
                var piece = new TownPlanner.Placement(track.Value.Id, centre, Mathf.Atan2(heading.x, heading.y) * Mathf.Rad2Deg, track.Value.Footprint);
                if (!Fits(outer, land, piece, placed, town.Streets)) break;
                pieces.Add(piece);
                at2 += heading * length;
            }
            // Tracks are walked over, so they only keep off what is placed, not off each other.
            foreach (var p in pieces) result.Pieces.Add(new Piece(p, "track"));
            if (cart.HasValue && pieces.Count >= 2)
            {
                var on = pieces[1];
                var c = new TownPlanner.Placement(cart.Value.Id, on.Centre, on.Yaw, cart.Value.Footprint);
                result.Pieces.Add(new Piece(c, "ore-cart"));
                placed.Add(c);
            }
            placed.AddRange(pieces);
        }

        private static bool Fits(TownPlanner.Site site, TradeChooser.Land land, TownPlanner.Placement p, List<TownPlanner.Placement> placed, List<TownPlanner.Street> streets)
        {
            var probe = new List<TownPlanner.Placement>(placed);
            var loose = Around(site, site.Radius); // the mine's reach and floor rules, with a small gap
            loose.Gap = 0.5f;
            return TownPlanner.TryPut(loose, new TownPlanner.Kind(p.Id, "track", p.Footprint), probe, streets, p.Centre, p.Yaw);
        }

        // --- Docks -----------------------------------------------------------------------------------------------

        private static void PlanDocks(TownPlanner.Site site, SettlementTrade trade, IReadOnlyList<TownPlanner.Kind> kinds, TownPlanner.Layout town,
            TradeChooser.Land land, float seaLevel, List<TownPlanner.Placement> placed, Result result)
        {
            if (land.IsWater == null || land.HeightAt == null) return;
            var wanted = trade == SettlementTrade.Fishing ? 2 : 1;
            var boat = First(kinds, "boat");

            // Every way out to the water from the place, nearest first.
            var shores = new List<(float distance, Vector2 water, Vector2 way)>();
            for (var k = 0; k < 90; k++)
            {
                var way = Rotate(Vector2.right, k * 2f * Mathf.PI / 90f);
                // A fishing place goes as far as it looked for its water; any other only to the water at its edge.
                var reach = site.Radius + (trade == SettlementTrade.Fishing ? Mathf.Max(WaterReach, land.Reach) : WaterReach);
                for (var d = 4f; d <= reach; d += 1f)
                {
                    var p = site.Centre + way * d;
                    if (land.IsWater(p.x, p.y)) { shores.Add((d, p, way)); break; }
                }
            }
            shores.Sort((a, b) => a.distance.CompareTo(b.distance));

            var made = new List<Vector2>();
            foreach (var (_, shore, way) in shores)
            {
                if (result.Docks.Count >= wanted) break;
                var tooClose = false;
                foreach (var m in made) if ((m - shore).magnitude < 30f) tooClose = true;
                if (tooClose) continue;
                var dock = TryDock(site, land, seaLevel, placed, town.Streets, shore, way);
                if (dock == null) continue;
                result.Docks.Add(dock);
                made.Add(shore);
                // Keep buildings and boats off the deck.
                var start = new Vector2(dock[0].x, dock[0].z);
                var end = new Vector2(dock[dock.Count - 1].x, dock[dock.Count - 1].z);
                var deck = new TownPlanner.Placement("dock", (start + end) / 2f, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg,
                    new Vector2(Result.DockHalfWidth * 2f, (end - start).magnitude));
                placed.Add(deck);
                if (boat.HasValue) MoorBoats(boat.Value, land, seaLevel, placed, result, dock, way, trade == SettlementTrade.Fishing ? 2 : 1);
            }
        }

        /// <summary>
        /// A dock along <paramref name="way"/> out over the water that begins at <paramref name="water"/>: from the
        /// nearest ground behind it that can be built on (so it is reached from the land, across any beach), level with
        /// that ground, a little over the water, reaching at least <see cref="MinDockOverWater"/> out. Null if the bank
        /// is too high, the water too narrow a strip, or something is in the way.
        /// </summary>
        private static List<Vector3> TryDock(TownPlanner.Site site, TradeChooser.Land land, float seaLevel, List<TownPlanner.Placement> placed,
            List<TownPlanner.Street> streets, Vector2 water, Vector2 way)
        {
            var back = -1f;
            for (var d = 1f; d <= 14f; d += 1f)
            {
                var p = water - way * d;
                if (land.IsWater(p.x, p.y)) continue;
                // Ground that can be built on and walked: not a steep bank (the bake's own buildable test is only "dry").
                if ((site.Buildable == null || site.Buildable(p.x, p.y)) && TradeChooser.SlopeAt(land.HeightAt, p.x, p.y) <= MaxShoreDegrees) { back = d; break; }
            }
            if (back < 0f) return null; // no ground to reach it from
            var start = water - way * back;
            if (site.DistanceToRoad != null && site.DistanceToRoad(start.x, start.y) < 0f) return null; // not off a road or bridge end
            var height = land.HeightAt(start.x, start.y) + 0.1f;
            var over = 0f;
            for (var d = 0f; d <= DockLength; d += 1f)
            {
                var p = water + way * d;
                if (!land.IsWater(p.x, p.y)) break;
                var surface = Mathf.Max(land.HeightAt(p.x, p.y), seaLevel);
                if (height - surface < 0.3f || height - surface > 3.5f) return null; // the deck sits just over the water
                over = d;
            }
            if (over < MinDockOverWater) return null;
            var end = water + way * over;
            var span = new TownPlanner.Placement("dock", (start + end) / 2f, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, new Vector2(Result.DockHalfWidth * 2f, (end - start).magnitude));
            foreach (var other in placed)
                if (Overlaps(span, other, 1f)) return null;
            if (streets != null)
                foreach (var street in streets)
                    if (TownPlanner.DistanceToSegment(end, street.From, street.To) < street.HalfWidth) return null;
            var points = new List<Vector3>();
            var length = (end - start).magnitude;
            for (var d = 0f; d < length; d += 2f)
            {
                var p = start + way * d;
                points.Add(new Vector3(p.x, height, p.y));
            }
            points.Add(new Vector3(end.x, height, end.y));
            return points;
        }

        private static void MoorBoats(TownPlanner.Kind boat, TradeChooser.Land land, float seaLevel, List<TownPlanner.Placement> placed, Result result,
            List<Vector3> dock, Vector2 way, int count)
        {
            var right = new Vector2(way.y, -way.x);
            var end = new Vector2(dock[dock.Count - 1].x, dock[dock.Count - 1].z);
            var put = 0;
            foreach (var along in new[] { 3f, 8f, 13f })
            foreach (var side in new[] { 1f, -1f })
            {
                if (put >= count) return;
                var at = end - way * along + right * side * (Result.DockHalfWidth + boat.Footprint.x / 2f + 0.6f);
                var p = new TownPlanner.Placement(boat.Id, at, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, boat.Footprint);
                var wet = true;
                foreach (var c in TownPlanner.Corners(p, 0f)) if (!land.IsWater(c.x, c.y)) wet = false;
                if (!wet) continue;
                var clear = true;
                foreach (var other in placed) if (Overlaps(p, other, 0.4f)) clear = false;
                if (!clear) continue;
                placed.Add(p);
                result.Pieces.Add(new Piece(p, "boat", Mathf.Max(land.HeightAt(at.x, at.y), seaLevel)));
                put++;
            }
        }

        // --- Helpers ---------------------------------------------------------------------------------------------

        /// <summary>A copy of the site reaching to <paramref name="radius"/>, for what stands round the place.</summary>
        private static TownPlanner.Site Around(TownPlanner.Site site, float radius)
        {
            var outer = new TownPlanner.Site
            {
                Centre = site.Centre, Radius = radius, Style = site.Style, SquareRadius = site.SquareRadius, DistanceToRoad = site.DistanceToRoad,
                RoadClearance = site.RoadClearance, Gap = site.Gap, HeightAt = site.HeightAt, Buildable = site.Buildable, MaxRise = site.MaxRise, Trade = site.Trade,
            };
            outer.KeepClear.AddRange(site.KeepClear);
            return outer;
        }

        private static bool Dry(TownPlanner.Site site, TradeChooser.Land land, float x, float z) =>
            (land.IsWater == null || !land.IsWater(x, z)) && (site.Buildable == null || site.Buildable(x, z));

        /// <summary>The nearest point to <paramref name="centre"/> between the two distances where <paramref name="test"/> holds.</summary>
        private static bool Nearest(Vector2 centre, float from, float to, System.Func<float, float, bool> test, out Vector2 found)
        {
            for (var d = from; d <= to; d += 2f)
            for (var k = 0; k < 90; k++)
            {
                var p = centre + Rotate(Vector2.right, k * 2f * Mathf.PI / 90f) * d;
                if (test(p.x, p.y)) { found = p; return true; }
            }
            found = default;
            return false;
        }

        /// <summary>The way up the slope at <paramref name="at"/>, or zero on flat ground.</summary>
        private static Vector2 Uphill(System.Func<float, float, float> heightAt, Vector2 at)
        {
            const float step = 2f;
            var g = new Vector2(heightAt(at.x + step, at.y) - heightAt(at.x - step, at.y), heightAt(at.x, at.y + step) - heightAt(at.x, at.y - step));
            return g.sqrMagnitude < 1e-6f ? Vector2.zero : g.normalized;
        }

        private static Vector2 Rotate(Vector2 v, float radians)
        {
            var c = Mathf.Cos(radians);
            var s = Mathf.Sin(radians);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static TownPlanner.Kind? First(IReadOnlyList<TownPlanner.Kind> kinds, string role)
        {
            foreach (var k in kinds) if (k.Role == role) return k;
            return null;
        }

        /// <summary>Two footprints, each grown by half the gap, overlap.</summary>
        public static bool Overlaps(TownPlanner.Placement a, TownPlanner.Placement b, float gap)
        {
            var ca = TownPlanner.Corners(a, gap / 2f);
            var cb = TownPlanner.Corners(b, gap / 2f);
            TownPlanner.Axes(a.Yaw, out var ar, out var af);
            TownPlanner.Axes(b.Yaw, out var br, out var bf);
            foreach (var axis in new[] { ar, af, br, bf })
            {
                float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
                foreach (var c in ca) { var d = Vector2.Dot(c, axis); minA = Mathf.Min(minA, d); maxA = Mathf.Max(maxA, d); }
                foreach (var c in cb) { var d = Vector2.Dot(c, axis); minB = Mathf.Min(minB, d); maxB = Mathf.Max(maxB, d); }
                if (maxA < minB || maxB < minA) return false;
            }
            return true;
        }
    }
}
