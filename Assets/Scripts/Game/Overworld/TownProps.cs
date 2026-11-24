using System.Collections.Generic;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The small things that make a place feel lived in (ticket 87): lamp posts along the streets, stalls and benches
    /// on the square, crates and barrels by the shops and stores, a sign at each inn and shop, carts by the stables,
    /// washing lines behind houses and fences round yards and gardens. Laid out at bake time after the buildings, by
    /// rules: nothing stands in a street, in a doorway, in a building or on the gate board's clear ground. Props are
    /// for looks and can be walked through; only fences block, with a gap in front of the house for the gate.
    /// The same inputs always give the same props.
    /// </summary>
    public static class TownProps
    {
        public const string Lamp = "lamp", Stall = "stall", Cart = "cart", Crate = "crate", Barrel = "barrel", Sign = "sign",
            Bench = "bench", WashingLine = "washing-line", Fence = "fence", Fountain = "fountain";

        public static readonly string[] Roles = { Lamp, Stall, Cart, Crate, Barrel, Sign, Bench, WashingLine, Fence, Fountain };

        /// <summary>Whether a kind's role is one of these small props (drawn instanced, not laid out as a building).</summary>
        public static bool IsProp(string role)
        {
            foreach (var r in Roles) if (r == role) return true;
            return false;
        }

        /// <summary>Metres between lamp posts along a street.</summary>
        public const float LampSpacing = 14f;

        /// <summary>The ground in front of a building's door that stays clear: its width, and how far out it reaches.</summary>
        public static readonly Vector2 DoorwayZone = new Vector2(2.8f, 3f);

        /// <summary>The clear ground in front of <paramref name="building"/>'s door (door to +Z).</summary>
        public static TownPlanner.Placement Doorway(TownPlanner.Placement building)
        {
            TownPlanner.Axes(building.Yaw, out _, out var forward);
            return new TownPlanner.Placement("doorway", building.Centre + forward * (building.Footprint.y / 2f + DoorwayZone.y / 2f), building.Yaw, DoorwayZone);
        }

        public static List<TownPlanner.Placement> Plan(TownPlanner.Site site, TownPlanner.Layout layout, IReadOnlyList<TownPlanner.Kind> kinds,
            IReadOnlyList<TownPlanner.Placement> otherObstacles = null)
        {
            var props = new List<TownPlanner.Placement>();
            if (layout == null || kinds == null) return props;
            var roleOf = new Dictionary<string, string>();
            var propKind = new Dictionary<string, TownPlanner.Kind>();
            foreach (var k in kinds)
            {
                roleOf[k.Id] = k.Role;
                if (IsProp(k.Role) && !propKind.ContainsKey(k.Role)) propKind[k.Role] = k;
            }
            if (propKind.Count == 0) return props;

            var obstacles = new List<TownPlanner.Placement>(layout.Buildings);
            if (otherObstacles != null) obstacles.AddRange(otherObstacles);
            var doorways = new List<TownPlanner.Placement>();
            foreach (var b in layout.Buildings) doorways.Add(Doorway(b));
            var seed = (int)EnvironmentScatter.Hash(Mathf.RoundToInt(site.Centre.x), Mathf.RoundToInt(site.Centre.y), 87, 0);

            bool Try(string role, Vector2 at, float yaw, float streetClear = 0.25f)
            {
                if (!propKind.TryGetValue(role, out var kind)) return false;
                var candidate = new TownPlanner.Placement(kind.Id, at, yaw, kind.Footprint);
                if (!Fits(site, layout, candidate, obstacles, doorways, props, streetClear)) return false;
                props.Add(candidate);
                return true;
            }

            LampsAlongStreets(site, layout, Try);
            TheSquare(site, layout, roleOf, Try, seed);
            foreach (var b in layout.Buildings)
            {
                if (!roleOf.TryGetValue(b.Id, out var role)) continue;
                var h = (int)(EnvironmentScatter.Hash(seed, Mathf.RoundToInt(b.Centre.x * 7f), Mathf.RoundToInt(b.Centre.y * 7f), 5) % 100u);
                ByTheDoor(b, role, h, Try);
                if (role == "house" && h < 35) FenceRound(b, Try, 1.4f);
                else if ((role == "barn" || role == "stables" || role == "granary") && h < 60) FenceRound(b, Try, 1.8f);
                if (role == "house" && h >= 35 && h < 60) Behind(b, WashingLine, 1.3f, Try);
            }
            return props;
        }

        // --- Rules ---------------------------------------------------------------------------------------

        private delegate bool TryPut(string role, Vector2 at, float yaw, float streetClear = 0.25f);

        private static void LampsAlongStreets(TownPlanner.Site site, TownPlanner.Layout layout, TryPut put)
        {
            foreach (var street in layout.Streets)
            {
                var length = (street.To - street.From).magnitude;
                if (length < 8f) continue;
                var dir = (street.To - street.From) / length;
                var normal = new Vector2(-dir.y, dir.x);
                var side = 1f;
                for (var s = 5f; s < length - 2f; s += LampSpacing)
                {
                    var at = street.From + dir * s + normal * side * (street.HalfWidth + 0.6f);
                    var yaw = Mathf.Atan2(-normal.x * side, -normal.y * side) * Mathf.Rad2Deg;
                    put(TownProps.Lamp, at, yaw);
                    side = -side; // alternating sides, so a long street is lit evenly
                }
            }
        }

        private static void TheSquare(TownPlanner.Site site, TownPlanner.Layout layout, Dictionary<string, string> roleOf, TryPut put, int seed)
        {
            var stalls = site.Style == TownStyle.GuildTown ? 6 : site.Style == TownStyle.Castle ? 3 : 2;
            var benches = site.Style == TownStyle.GuildTown ? 4 : 1;
            var start = EnvironmentScatter.Unit(EnvironmentScatter.Hash(seed, 3, 0, 0)) * 2f * Mathf.PI;
            for (var i = 0; i < stalls; i++)
                OnTheRing(site, start + i * 2f * Mathf.PI / stalls, site.SquareRadius * 0.82f, Stall, put);
            // The guild town's fountain stands in the square opposite the board, off the middle where players arrive (ticket 89).
            if (site.Style == TownStyle.GuildTown) OnTheRing(site, -Mathf.PI / 2f, site.SquareRadius * 0.45f, Fountain, put);
            for (var i = 0; i < benches; i++)
                OnTheRing(site, start + Mathf.PI / stalls + i * 2f * Mathf.PI / benches, site.SquareRadius * 0.5f, Bench, put);
        }

        private static void OnTheRing(TownPlanner.Site site, float angle, float radius, string role, TryPut put)
        {
            for (var step = 0; step < 24; step++) // round the ring from the first spot until one is free (a road may come across it)
            {
                var a = angle + (step % 2 == 0 ? 1f : -1f) * (step / 2) * 0.27f;
                var at = site.Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                var yaw = Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg; // facing the middle
                if (put(role, at, yaw)) return;
            }
        }

        /// <summary>Crates, barrels, carts and a sign by a building, on its side walls and front corners (never before the door).</summary>
        private static void ByTheDoor(TownPlanner.Placement b, string role, int h, TryPut put)
        {
            TownPlanner.Axes(b.Yaw, out var right, out var forward);
            var halfX = b.Footprint.x / 2f;
            var halfZ = b.Footprint.y / 2f;
            var side = h % 2 == 0 ? 1f : -1f;

            if (role == "inn" || role == "shop")
                for (var c = 0; c < 2; c++) // the corner front-right, else front-left
                    if (put(Sign, b.Centre + right * (side * (c == 0 ? 1f : -1f)) * (halfX - 0.4f) + forward * (halfZ + 0.5f), b.Yaw)) break;

            var stores = role == "shop" || role == "warehouse" || role == "inn" || role == "smithy" || role == "market" || role == "workshop" || role == "granary" || role == "barn" || role == "stables" || role == "woodyard";
            if (stores)
            {
                put(Barrel, b.Centre + right * side * (halfX + 0.8f) + forward * (halfZ * 0.3f), b.Yaw);
                put(Crate, b.Centre - right * side * (halfX + 0.8f) + forward * (-halfZ * 0.3f), b.Yaw + (h * 3 % 40));
                if (role == "warehouse" || role == "shop" || role == "market")
                    put(Crate, b.Centre + right * side * (halfX + 0.8f) + forward * (-halfZ * 0.35f), b.Yaw + (h * 5 % 40));
            }
            if (role == "stables" || role == "warehouse" || role == "barn")
                put(Cart, b.Centre - right * side * (halfX + 1.9f) + forward * (halfZ * 0.1f), b.Yaw + 90f);
        }

        private static void Behind(TownPlanner.Placement b, string role, float distance, TryPut put)
        {
            TownPlanner.Axes(b.Yaw, out _, out var forward);
            put(role, b.Centre - forward * (b.Footprint.y / 2f + distance), b.Yaw);
        }

        /// <summary>
        /// A fence round a building: runs of about three metres, a metre or two off its walls, left open in front of the
        /// door for the gate (a run that would fall in the doorway or across a street is dropped).
        /// </summary>
        private static void FenceRound(TownPlanner.Placement b, TryPut put, float grow)
        {
            var corners = TownPlanner.Corners(b, grow);
            for (var i = 0; i < 4; i++)
            {
                var from = corners[i];
                var to = corners[(i + 1) % 4];
                var length = (to - from).magnitude;
                var runs = Mathf.Max(1, Mathf.RoundToInt(length / 3f));
                var dir = (to - from) / length;
                var yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg; // its length (local +X) lies along the edge
                for (var r = 0; r < runs; r++)
                    put(Fence, from + dir * ((r + 0.5f) * length / runs), yaw, 0.5f);
            }
        }

        // --- Where a prop may stand -----------------------------------------------------------------------

        private static bool Fits(TownPlanner.Site site, TownPlanner.Layout layout, TownPlanner.Placement candidate,
            List<TownPlanner.Placement> obstacles, List<TownPlanner.Placement> doorways, List<TownPlanner.Placement> props, float streetClear)
        {
            var corners = TownPlanner.Corners(candidate, 0f);
            var samples = new List<Vector2>(corners) { candidate.Centre };
            float low = float.MaxValue, high = float.MinValue;
            foreach (var p in samples)
            {
                if ((p - site.Centre).sqrMagnitude > site.Radius * site.Radius) return false;
                if (site.DistanceToRoad != null && site.DistanceToRoad(p.x, p.y) < 0.5f) return false;
                foreach (var street in layout.Streets)
                    if (TownPlanner.DistanceToSegment(p, street.From, street.To) < street.HalfWidth + streetClear) return false; // never on a street
                if (site.Buildable != null && !site.Buildable(p.x, p.y)) return false;
                if (site.HeightAt != null)
                {
                    var h = site.HeightAt(p.x, p.y);
                    low = Mathf.Min(low, h);
                    high = Mathf.Max(high, h);
                }
            }
            if (site.HeightAt != null && high - low > site.MaxRise) return false;
            foreach (var (spot, radius) in site.KeepClear)
                if (TownPlanner.DistanceToRect(spot, candidate) < radius) return false;
            foreach (var other in obstacles)
                if (TownPlanner.Overlaps(candidate, other, 0.2f)) return false;
            foreach (var doorway in doorways)
                if (TownPlanner.Overlaps(candidate, doorway, 0f)) return false;
            foreach (var other in props)
                if (TownPlanner.Overlaps(candidate, other, 0f)) return false;
            return true;
        }
    }
}
