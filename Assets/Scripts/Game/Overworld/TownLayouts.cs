using System;
using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Each settlement's spots for its townsfolk (ticket 171), worked out from its baked buildings and props: every door and the inside behind
    /// it, each business's counter (ticket 172), the market stalls, the benches, the square, and where its trade is worked (the fields, the
    /// docks and net sheds, the stumps and sawmill, the mine). The same buildings always give the same spots.
    /// </summary>
    public static class TownLayouts
    {
        private static readonly HashSet<string> FarmRoles = new HashSet<string> { FarmFields.Wheat, FarmFields.Vegetables, FarmFields.Orchard, FarmFields.Pasture };
        private static readonly HashSet<string> FishRoles = new HashSet<string> { "net-shed", "fish-racks", "boat" };
        private static readonly HashSet<string> WoodRoles = new HashSet<string> { "stump", "log-pile", "sawmill", "woodyard" };
        private static readonly HashSet<string> MineRoles = new HashSet<string> { "mine", "spoil", "ore-cart", "smelter" };

        /// <summary>The work a place's trade gives its workers: farm, fish, wood or mine; null for none (the guild town).</summary>
        public static string WorkOf(SettlementTrade trade) => trade switch
        {
            SettlementTrade.Farming => "farm",
            SettlementTrade.Fishing => "fish",
            SettlementTrade.Lumber => "wood",
            SettlementTrade.Mining => "mine",
            _ => null,
        };

        /// <summary>The work done at a building of <paramref name="role"/>, or null.</summary>
        public static string WorkAt(string role) =>
            role == null ? null : FarmRoles.Contains(role) ? "farm" : FishRoles.Contains(role) ? "fish" : WoodRoles.Contains(role) ? "wood" : MineRoles.Contains(role) ? "mine" : null;

        public static List<TownLayout> Build(OverworldAsset overworld)
        {
            var layouts = new List<TownLayout>();
            if (overworld == null) return layouts;
            var buildings = overworld.Buildings;
            foreach (var settlement in overworld.Settlements)
            {
                if (settlement == null || string.IsNullOrEmpty(settlement.label)) continue;
                var layout = new TownLayout { PlaceId = settlement.label, Work = WorkOf(settlement.trade) };
                // Round the square: eight spots, clear of the middle (the board, the fountain).
                var ring = Mathf.Clamp(settlement.radius * 0.18f, 6f, 12f);
                for (var k = 0; k < 8; k++)
                {
                    var a = k * Mathf.PI / 4f + 0.2f;
                    var p = new Vector2(settlement.centre.x + Mathf.Cos(a) * ring, settlement.centre.z + Mathf.Sin(a) * ring);
                    if (overworld.IsUnderBuilding(p.x, p.y)) continue;
                    layout.Spots.Add(Spot(TownSpotKind.Square, p, settlement.centre.y));
                }
                for (var i = 0; i < buildings.Count; i++)
                {
                    var b = buildings[i];
                    if (b == null || !BelongsTo(b, settlement)) continue;
                    AddSpots(layout, b, i, settlement.trade);
                }
                // The docks (ticket 85): fishers work along them.
                foreach (var bridge in overworld.Bridges)
                    if (bridge != null && bridge.label != null && bridge.label.StartsWith("Docks: " + settlement.label, StringComparison.Ordinal) && bridge.points.Count > 0)
                        for (var k = 0; k < bridge.points.Count; k += Math.Max(1, bridge.points.Count / 3))
                        {
                            var q = bridge.points[k];
                            layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Work, Position = new Vec3(q.x, q.y, q.z), Work = "fish" });
                        }
                layouts.Add(layout);
            }
            return layouts;
        }

        /// <summary>A building belongs to a settlement when the bake says so; one baked before ticket 171 does when it stands within its reach.</summary>
        private static bool BelongsTo(OverworldAsset.BuildingData b, OverworldAsset.SettlementData s)
        {
            if (!string.IsNullOrEmpty(b.settlement)) return b.settlement == s.label;
            var dx = b.position.x - s.centre.x;
            var dz = b.position.z - s.centre.z;
            return dx * dx + dz * dz <= s.radius * s.radius * 1.6f;
        }

        private static void AddSpots(TownLayout layout, OverworldAsset.BuildingData b, int index, SettlementTrade trade)
        {
            var role = b.role;
            var hz = b.footprint.y / 2f;
            if (Interiors.IsEnterable(role))
            {
                var plan = Interiors.PlanFor(role, trade, b.footprint, Interiors.IdOf(b));
                layout.Spots.Add(Spot(TownSpotKind.Door, Interiors.ToWorld(b, new Vector2(0f, hz + 1.3f)), b.position.y, index));
                layout.Spots.Add(Spot(TownSpotKind.Inside, Interiors.ToWorld(b, plan.Inside), b.position.y, index));
                if (plan.HasCounter && b.ShopId != null)
                {
                    var keeper = Spot(TownSpotKind.Counter, Interiors.ToWorld(b, plan.Keeper), b.position.y, index);
                    keeper.Work = b.ShopId;
                    layout.Spots.Add(keeper);
                }
            }
            else if (role == TownProps.Stall)
            {
                layout.Spots.Add(Spot(TownSpotKind.Stall, Interiors.ToWorld(b, new Vector2(0f, hz + 0.9f)), b.position.y, index));
                if (b.ShopId != null)
                {
                    var keeper = Spot(TownSpotKind.Counter, Interiors.ToWorld(b, new Vector2(0f, -hz - 0.6f)), b.position.y, index);
                    keeper.Work = b.ShopId;
                    layout.Spots.Add(keeper);
                }
            }
            else if (role == TownProps.Bench) layout.Spots.Add(Spot(TownSpotKind.Bench, Interiors.ToWorld(b, new Vector2(0f, 0.45f)), b.position.y, index));
            var work = WorkAt(role);
            if (work == null) return;
            if (FarmRoles.Contains(role))
            {
                // Across the field, among its rows.
                foreach (var (fx, fz) in new[] { (-0.25f, -0.2f), (0.25f, 0.15f), (0f, 0.3f) })
                {
                    var spot = Spot(TownSpotKind.Work, Interiors.ToWorld(b, new Vector2(fx * b.footprint.x, fz * b.footprint.y)), b.position.y, index);
                    spot.Work = work;
                    layout.Spots.Add(spot);
                }
            }
            else
            {
                var spot = Spot(TownSpotKind.Work, Interiors.ToWorld(b, new Vector2(0f, hz + 1.2f)), b.position.y, index);
                spot.Work = work;
                layout.Spots.Add(spot);
            }
        }

        private static TownSpot Spot(TownSpotKind kind, Vector2 at, float y, int building = -1) =>
            new TownSpot { Kind = kind, Position = new Vec3(at.x, y, at.y), Building = building };
    }

    /// <summary>
    /// Where herds of wild animals live (ticket 171), planned by the bake: a jittered grid over the land, each site kept off water, steep and
    /// built-on ground and out of every settlement, and named for the land round it: pasture by a village's pastures, fields by its crops,
    /// coast by the sea, woods in a forest, hills on high or sloping ground, and fields elsewhere. The same land always gives the same sites.
    /// </summary>
    public static class WildlifePlanner
    {
        /// <summary>How far a herd's site keeps from a road, in metres.</summary>
        public const float RoadShyness = 45f;

        public sealed class Land
        {
            public Func<float, float, float> HeightAt;
            public Func<float, float, bool> IsWater;
            public Func<float, float, bool> IsForest;
            /// <summary>Dry, walkable ground an animal may stand on; null for any that is not water.</summary>
            public Func<float, float, bool> Standable;

            /// <summary>Whether a road runs within <see cref="RoadShyness"/> of (x, z): animals keep off them; null for no roads.</summary>
            public Func<float, float, bool> NearRoad;
        }

        public static List<OverworldAsset.WildSiteData> Plan(Vector2 origin, Vector2 size, float spacing, float keepShare, Land land,
            IReadOnlyList<OverworldAsset.SettlementData> settlements, IReadOnlyList<OverworldAsset.BuildingData> buildings, int seed = 171)
        {
            var sites = new List<OverworldAsset.WildSiteData>();
            if (land?.HeightAt == null || spacing <= 0f) return sites;
            var columns = Mathf.FloorToInt(size.x / spacing);
            var rows = Mathf.FloorToInt(size.y / spacing);
            for (var j = 0; j < rows; j++)
            for (var i = 0; i < columns; i++)
            {
                var h = EnvironmentScatter.Hash(seed, i, j, 0);
                if (EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 1, 0, 0)) > keepShare) continue;
                var x = origin.x + (i + 0.15f + 0.7f * EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 2, 0, 0))) * spacing;
                var z = origin.y + (j + 0.15f + 0.7f * EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 3, 0, 0))) * spacing;
                if (land.IsWater != null && land.IsWater(x, z)) continue;
                if (land.Standable != null && !land.Standable(x, z)) continue;
                if (land.NearRoad != null && land.NearRoad(x, z)) continue; // herds keep off the roads
                if (InASettlement(x, z, settlements, 25f) || UnderABuilding(x, z, buildings)) continue;
                var y = land.HeightAt(x, z);
                sites.Add(new OverworldAsset.WildSiteData { position = new Vector3(x, y, z), habitat = HabitatAt(x, z, y, land, buildings) });
            }
            return sites;
        }

        public static string HabitatAt(float x, float z, float y, Land land, IReadOnlyList<OverworldAsset.BuildingData> buildings)
        {
            // By a village's fields or pastures (ticket 86).
            var nearPasture = false;
            var nearCrops = false;
            if (buildings != null)
                foreach (var b in buildings)
                {
                    if (b == null || b.role == null) continue;
                    var dx = b.position.x - x;
                    var dz = b.position.z - z;
                    if (dx * dx + dz * dz > 140f * 140f) continue;
                    if (b.role == FarmFields.Pasture) nearPasture = true;
                    else if (b.role == FarmFields.Wheat || b.role == FarmFields.Vegetables || b.role == FarmFields.Orchard) nearCrops = true;
                }
            if (nearPasture) return Habitats.Pasture;
            if (land.IsWater != null)
                for (var k = 0; k < 8; k++)
                {
                    var a = k * Mathf.PI / 4f;
                    if (land.IsWater(x + Mathf.Cos(a) * 45f, z + Mathf.Sin(a) * 45f)) return Habitats.Coast;
                }
            if (land.IsForest != null && land.IsForest(x, z)) return Habitats.Woods;
            var slope = Mathf.Max(Mathf.Abs(land.HeightAt(x + 10f, z) - land.HeightAt(x - 10f, z)), Mathf.Abs(land.HeightAt(x, z + 10f) - land.HeightAt(x, z - 10f))) / 20f;
            if (slope > 0.22f || y > 160f) return Habitats.Hills;
            return nearCrops ? Habitats.Fields : Habitats.Fields;
        }

        private static bool InASettlement(float x, float z, IReadOnlyList<OverworldAsset.SettlementData> settlements, float margin)
        {
            if (settlements == null) return false;
            foreach (var s in settlements)
            {
                if (s == null) continue;
                var dx = s.centre.x - x;
                var dz = s.centre.z - z;
                var r = s.radius + margin;
                if (dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }

        private static bool UnderABuilding(float x, float z, IReadOnlyList<OverworldAsset.BuildingData> buildings)
        {
            if (buildings == null) return false;
            foreach (var b in buildings)
                if (b != null && TownPlanner.Contains(new Vector2(b.position.x, b.position.z), b.yaw, b.footprint, x, z, 3f)) return true;
            return false;
        }
    }
}
