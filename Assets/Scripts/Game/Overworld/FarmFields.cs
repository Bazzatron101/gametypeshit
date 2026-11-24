using System.Collections.Generic;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Farmland round a village or castle (ticket 86): patches of wheat, vegetables, an orchard and a pasture on flat,
    /// dry ground just outside the place, with farmhouses and barns among them and, for a farming place, a windmill.
    /// A pasture is fenced all round but for a gate. Fields keep off roads, streets, water, steep ground and each other;
    /// nature is cleared from under every one (the bake clears each building's footprint), and crops can be walked
    /// through, though fences, houses, barns and mills block like any footprint. Laid out at bake time, the same every
    /// time for the same land.
    /// </summary>
    public static class FarmFields
    {
        public const string Wheat = "field-wheat", Vegetables = "field-vegetables", Orchard = "orchard", Pasture = "pasture", Windmill = "windmill", Farmhouse = "farmhouse";

        public static readonly string[] FieldRoles = { Wheat, Vegetables, Orchard, Pasture };

        public static bool IsField(string role)
        {
            foreach (var r in FieldRoles) if (r == role) return true;
            return false;
        }

        /// <summary>How far past a place's edge its farmland may reach, in metres.</summary>
        public const float Reach = 70f;

        /// <summary>The most the ground may rise or fall under one field: crops lie flat.</summary>
        public const float MaxRise = 1f;

        /// <summary>Fields round a farming place, and round any other.</summary>
        public const int FarmingFields = 9, OtherFields = 3;

        private static readonly string[] FieldOrder = { Wheat, Pasture, Vegetables, Wheat, Orchard, Wheat, Vegetables, Pasture, Wheat, Orchard, Vegetables, Wheat };

        public static List<TradeGrounds.Piece> Plan(TownPlanner.Site site, TownPlanner.Layout town, IReadOnlyList<TownPlanner.Kind> kinds, SettlementTrade trade,
            IReadOnlyList<TownPlanner.Placement> already = null)
        {
            var pieces = new List<TradeGrounds.Piece>();
            if (site.Style == TownStyle.GuildTown) return pieces; // the guild town's own farmland is not this ticket's
            var placed = new List<TownPlanner.Placement>(town.Buildings);
            if (already != null) placed.AddRange(already);
            var farming = trade == SettlementTrade.Farming;

            var outer = new TownPlanner.Site
            {
                Centre = site.Centre, Radius = site.Radius + Reach, Style = site.Style, SquareRadius = site.Radius + 1f, DistanceToRoad = site.DistanceToRoad,
                RoadClearance = Mathf.Max(site.RoadClearance, 1.5f), Gap = 1.2f, HeightAt = site.HeightAt, Buildable = site.Buildable, MaxRise = MaxRise, Trade = site.Trade,
            };
            outer.KeepClear.AddRange(site.KeepClear);
            var seed = (int)EnvironmentScatter.Hash(Mathf.RoundToInt(site.Centre.x), Mathf.RoundToInt(site.Centre.y), 86, 0);

            // The order things go in: the mill first (it wants the best spot), then houses and barns among the fields.
            var order = new List<string>();
            if (farming) order.Add(Windmill);
            var fields = farming ? FarmingFields : OtherFields;
            for (var i = 0; i < fields; i++)
            {
                order.Add(FieldOrder[i % FieldOrder.Length]);
                if (i == 0) order.Add(Farmhouse); // beside the first field
                if (i == 1) order.Add("barn");
                if (farming && i == 4) order.Add(Farmhouse);
                if (farming && i == 6) order.Add("barn");
            }

            for (var i = 0; i < order.Count; i++)
            {
                var kind = First(kinds, order[i]);
                if (!kind.HasValue) continue;
                if (!PlaceOne(outer, site, town, kind.Value, placed, pieces, seed, i, out var put)) continue;
                pieces.Add(new TradeGrounds.Piece(put, order[i]));
                if (order[i] == Pasture) Fence(outer, town, kinds, put, placed, pieces);
            }
            return pieces;
        }

        /// <summary>The ground a farm's pieces may stand on is tried at random but near first, so farmland hugs the place.</summary>
        private static bool PlaceOne(TownPlanner.Site outer, TownPlanner.Site site, TownPlanner.Layout town, TownPlanner.Kind kind, List<TownPlanner.Placement> placed,
            List<TradeGrounds.Piece> pieces, int seed, int index, out TownPlanner.Placement put)
        {
            if (kind.Role == Farmhouse || kind.Role == "barn") return BesideAField(outer, town, kind, placed, pieces, seed, index, out put);
            var depth = Mathf.Max(kind.Footprint.x, kind.Footprint.y);
            var from = site.Radius + depth / 2f + 2f;
            var to = site.Radius + Reach - depth / 2f;
            for (var attempt = 0; attempt < 260; attempt++)
            {
                var u = EnvironmentScatter.Unit(EnvironmentScatter.Hash(seed, 11 + index, attempt, 0));
                var v = EnvironmentScatter.Unit(EnvironmentScatter.Hash(seed, 12 + index, attempt, 1));
                var ring = from + (to - from) * u * u; // nearer the place more often
                var a = v * 2f * Mathf.PI;
                var at = site.Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ring;
                if (outer.Buildable != null && !outer.Buildable(at.x, at.y)) continue; // the cheap tests first
                var yaw = Mathf.Atan2(-Mathf.Cos(a), -Mathf.Sin(a)) * Mathf.Rad2Deg; // its door, if it has one, to the place
                if (!TownPlanner.TryPut(outer, kind, placed, town.Streets, at, yaw)) continue;
                put = placed[placed.Count - 1];
                return true;
            }
            put = default;
            return false;
        }

        /// <summary>A farmhouse or barn stands beside a field already laid out, its door to the place: among the fields, not apart from them.</summary>
        private static bool BesideAField(TownPlanner.Site outer, TownPlanner.Layout town, TownPlanner.Kind kind, List<TownPlanner.Placement> placed,
            List<TradeGrounds.Piece> pieces, int seed, int index, out TownPlanner.Placement put)
        {
            var fields = new List<TownPlanner.Placement>();
            foreach (var piece in pieces) if (IsField(piece.Role)) fields.Add(piece.Placement);
            put = default;
            if (fields.Count == 0) return false;
            var depth = Mathf.Max(kind.Footprint.x, kind.Footprint.y);
            for (var attempt = 0; attempt < 160; attempt++)
            {
                var field = fields[(int)(EnvironmentScatter.Hash(seed, 21 + index, attempt, 2) % (uint)fields.Count)];
                var a = EnvironmentScatter.Unit(EnvironmentScatter.Hash(seed, 22 + index, attempt, 3)) * 2f * Mathf.PI;
                var way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var at = field.Centre + way * (Mathf.Max(field.Footprint.x, field.Footprint.y) / 2f + depth / 2f + 1.5f);
                if (outer.Buildable != null && !outer.Buildable(at.x, at.y)) continue;
                var toPlace = (outer.Centre - at).normalized;
                if (!TownPlanner.TryPut(outer, kind, placed, town.Streets, at, Mathf.Atan2(toPlace.x, toPlace.y) * Mathf.Rad2Deg)) continue;
                put = placed[placed.Count - 1];
                return true;
            }
            return false;
        }

        /// <summary>A fence round a pasture in runs of about three metres, a gap on the door side for the gate.</summary>
        private static void Fence(TownPlanner.Site outer, TownPlanner.Layout town, IReadOnlyList<TownPlanner.Kind> kinds, TownPlanner.Placement pasture,
            List<TownPlanner.Placement> placed, List<TradeGrounds.Piece> pieces)
        {
            var fence = First(kinds, TownProps.Fence);
            if (!fence.HasValue) return;
            var loose = new TownPlanner.Site
            {
                Centre = outer.Centre, Radius = outer.Radius, Style = outer.Style, SquareRadius = outer.SquareRadius, DistanceToRoad = outer.DistanceToRoad,
                RoadClearance = outer.RoadClearance, Gap = 0.2f, HeightAt = outer.HeightAt, Buildable = outer.Buildable, MaxRise = 2f, Trade = outer.Trade,
            };
            var corners = TownPlanner.Corners(pasture, 1f);
            for (var i = 0; i < 4; i++)
            {
                var from = corners[i];
                var to = corners[(i + 1) % 4];
                var length = (to - from).magnitude;
                var runs = Mathf.Max(1, Mathf.RoundToInt(length / 3f));
                var dir = (to - from) / length;
                var yaw = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg;
                for (var r = 0; r < runs; r++)
                {
                    var along = (r + 0.5f) * length / runs;
                    if (i == 2 && Mathf.Abs(along - length / 2f) < 1.6f) continue; // the gate, on the door side
                    var at = from + dir * along;
                    if (!TownPlanner.TryPut(loose, fence.Value, placed, town.Streets, at, yaw)) continue;
                    pieces.Add(new TradeGrounds.Piece(placed[placed.Count - 1], TownProps.Fence));
                }
            }
        }

        private static TownPlanner.Kind? First(IReadOnlyList<TownPlanner.Kind> kinds, string role)
        {
            foreach (var k in kinds) if (k.Role == role) return k;
            return null;
        }
    }
}
