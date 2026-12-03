using System.Collections.Generic;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Each place has a trade from where it stands (ticket 85): by the forest lumber, by steep ground mining, by the
    /// water fishing, on open flat land farming. The trade adds its buildings to the place, and puts what belongs
    /// outside round it: stumps at the forest's edge, a mine at the foot of a rock face, docks out over the water.
    /// </summary>
    public class SettlementTradeTest
    {
        private const string ContinentPath = "Assets/Data/Overworld/Continent.asset";
        private const float Sea = 4f;
        private static readonly Vector2 Centre = new Vector2(100f, 100f);

        // --- Synthetic land ------------------------------------------------------------------------------------------

        private static TradeChooser.Land Land(System.Func<float, float, float> height = null, System.Func<float, float, bool> water = null,
            System.Func<float, float, bool> forest = null) => new TradeChooser.Land
        {
            HeightAt = height ?? ((x, z) => 6f),
            IsWater = water ?? ((x, z) => false),
            IsForest = forest ?? ((x, z) => false),
        };

        /// <summary>A lake east of x = 160: the land at 6 m, a gentle shore down to a bed below the sea, so the water stands at 4 m.</summary>
        private static float LakeHeight(float x, float z) => Mathf.Clamp(6f - (x - 158f) * 0.5f, 1f, 6f);
        private static bool Lake(float x, float z) => x > 160f;

        /// <summary>A rock face rising steeply west of x = 20.</summary>
        private static float CliffHeight(float x, float z) => x < 20f ? 6f + (20f - x) * 2f : 6f;

        /// <summary>A forest north of z = 175.</summary>
        private static bool NorthWood(float x, float z) => z > 175f;

        [Test]
        public void TheTradeComesFromTheLand()
        {
            Assert.That(TradeChooser.Choose(Centre, 48f, Land()), Is.EqualTo(SettlementTrade.Farming), "open flat land farms");
            Assert.That(TradeChooser.Choose(Centre, 48f, Land(LakeHeight, Lake)), Is.EqualTo(SettlementTrade.Fishing), "by a lake");
            Assert.That(TradeChooser.Choose(Centre, 48f, Land(CliffHeight)), Is.EqualTo(SettlementTrade.Mining), "under a rock face");
            Assert.That(TradeChooser.Choose(Centre, 48f, Land(forest: (x, z) => true)), Is.EqualTo(SettlementTrade.Lumber), "in the woods");
            Assert.That(TradeChooser.Choose(Centre, 48f, Land(forest: (x, z) => (Mathf.FloorToInt(x / 10f) + Mathf.FloorToInt(z / 10f)) % 4 == 0)),
                Is.EqualTo(SettlementTrade.Farming), "a few trees are not a forest");
        }

        [Test]
        public void ATradeIsNamedWithThePlace()
        {
            var lumber = new OverworldAsset.SettlementData { label = "Pinewatch", style = TownStyle.Village, trade = SettlementTrade.Lumber };
            var mining = new OverworldAsset.SettlementData { label = "Quarrygate", style = TownStyle.Castle, trade = SettlementTrade.Mining };
            var guild = new OverworldAsset.SettlementData { label = "Guild town", style = TownStyle.GuildTown, trade = SettlementTrade.Auto };
            Assert.That(lumber.Title, Is.EqualTo("Pinewatch, a lumber village"));
            Assert.That(mining.Title, Is.EqualTo("Quarrygate, a mining castle town"));
            Assert.That(guild.Title, Is.EqualTo("Guild town"));
        }

        // --- Layouts -------------------------------------------------------------------------------------------------

        private static readonly TownPlanner.Kind[] Kinds =
        {
            new TownPlanner.Kind("inn", "inn", new Vector2(9f, 7f)),
            new TownPlanner.Kind("well", "well", new Vector2(2.4f, 2.4f)),
            new TownPlanner.Kind("house", "house", new Vector2(6f, 5f)),
            new TownPlanner.Kind("cottage", "house", new Vector2(5f, 4.5f)),
            new TownPlanner.Kind("sawmill", "sawmill", new Vector2(10f, 7f)),
            new TownPlanner.Kind("woodyard", "woodyard", new Vector2(9f, 7f)),
            new TownPlanner.Kind("log-pile", "log-pile", new Vector2(4.5f, 2.6f)),
            new TownPlanner.Kind("stump", "stump", new Vector2(0.9f, 0.9f)),
            new TownPlanner.Kind("mine", "mine", new Vector2(7f, 5f)),
            new TownPlanner.Kind("spoil-heap", "spoil", new Vector2(5f, 5f)),
            new TownPlanner.Kind("cart-track", "track", new Vector2(1.6f, 4f)),
            new TownPlanner.Kind("ore-cart", "ore-cart", new Vector2(1.4f, 2f)),
            new TownPlanner.Kind("smelter", "smelter", new Vector2(7f, 6f)),
            new TownPlanner.Kind("warehouse", "warehouse", new Vector2(10f, 8f)),
            new TownPlanner.Kind("net-shed", "net-shed", new Vector2(6f, 4.5f)),
            new TownPlanner.Kind("fish-racks", "fish-racks", new Vector2(5f, 2f)),
            new TownPlanner.Kind("boat", "boat", new Vector2(2.2f, 5f)),
            new TownPlanner.Kind("granary", "granary", new Vector2(6f, 6f)),
            new TownPlanner.Kind("barn", "barn", new Vector2(9f, 7f)),
        };

        private static TownPlanner.Site Village(SettlementTrade trade, TradeChooser.Land land) => new TownPlanner.Site
        {
            Centre = Centre, Radius = 48f, Style = TownStyle.Village, SquareRadius = 8f, Trade = trade, HeightAt = land.HeightAt,
            Buildable = (x, z) => !land.IsWater(x, z) && TradeChooser.SlopeAt(land.HeightAt, x, z) < 30f,
        };

        [TestCase(SettlementTrade.Lumber, "sawmill,woodyard")]
        [TestCase(SettlementTrade.Mining, "smelter")]
        [TestCase(SettlementTrade.Fishing, "net-shed,fish-racks")]
        [TestCase(SettlementTrade.Farming, "granary,barn")]
        public void ATradesBuildingsStandInThePlace(SettlementTrade trade, string wanted)
        {
            var ids = wanted.Split(',');
            var layout = TownPlanner.PlanTown(Village(trade, Land()), Kinds);
            foreach (var id in ids) Assert.That(layout.Buildings.Select(b => b.Id), Does.Contain(id), $"{trade}: {id}");
            var other = TownPlanner.PlanTown(Village(SettlementTrade.Farming, Land()), Kinds);
            if (trade != SettlementTrade.Farming) Assert.That(other.Buildings.Select(b => b.Id), Has.None.EqualTo(ids[0]), "only where it is the trade");
        }

        [Test]
        public void AMineStandsAtTheFootOfTheRockFace()
        {
            var land = Land(CliffHeight);
            var site = Village(SettlementTrade.Mining, land);
            var layout = TownPlanner.PlanTown(site, Kinds);
            var grounds = TradeGrounds.Plan(site, SettlementTrade.Mining, Kinds, layout, land, Sea);
            var mine = grounds.Pieces.Single(p => p.Role == "mine").Placement;

            TownPlanner.Axes(mine.Yaw, out _, out var forward);
            Assert.That(forward.x, Is.GreaterThan(0.9f), "its door looks out, away from the rock");
            var behind = mine.Centre - forward * (mine.Footprint.y / 2f + 2f);
            Assert.That(TradeChooser.SlopeAt(land.HeightAt, behind.x, behind.y), Is.GreaterThanOrEqualTo(30f), "its back is in the rock face");
            Assert.That(grounds.Pieces.Count(p => p.Role == "spoil"), Is.GreaterThanOrEqualTo(1), "spoil heaps beside it");
            var track = grounds.Pieces.Where(p => p.Role == "track").ToList();
            Assert.That(track.Count, Is.GreaterThanOrEqualTo(2), "a cart track from its door");
            Assert.That(grounds.Pieces.Count(p => p.Role == "ore-cart"), Is.EqualTo(1), "a cart on the track");
            Assert.That(Vector2.Distance(track.Last().Placement.Centre, Centre), Is.LessThan(Vector2.Distance(track.First().Placement.Centre, Centre)), "the track runs towards the place");
        }

        [Test]
        public void DocksReachOutOverTheWaterFromTheLand()
        {
            var land = Land(LakeHeight, Lake);
            var site = Village(SettlementTrade.Fishing, land);
            var layout = TownPlanner.PlanTown(site, Kinds);
            var grounds = TradeGrounds.Plan(site, SettlementTrade.Fishing, Kinds, layout, land, Sea);
            Assert.That(grounds.Docks.Count, Is.GreaterThanOrEqualTo(1));
            foreach (var dock in grounds.Docks) AssertDock(dock, land.HeightAt, land.IsWater, Sea, (x, z) => site.Buildable(x, z));
            var boats = grounds.Pieces.Where(p => p.Role == "boat").ToList();
            Assert.That(boats, Is.Not.Empty, "boats at the docks");
            foreach (var boat in boats)
            {
                Assert.That(TownPlanner.Corners(boat.Placement, 0f).All(c => Lake(c.x, c.y)), "a boat is on the water");
                Assert.That(boat.Height, Is.EqualTo(Sea).Within(0.01f), "and floats on it");
            }
        }

        [Test]
        public void AnyPlaceByTheWaterGetsDocksButOnlyFishingOnesKeepBoatsAndRacks()
        {
            var land = Land(LakeHeight, Lake);
            var site = Village(SettlementTrade.Farming, land);
            var layout = TownPlanner.PlanTown(site, Kinds);
            var grounds = TradeGrounds.Plan(site, SettlementTrade.Farming, Kinds, layout, land, Sea);
            Assert.That(grounds.Docks.Count, Is.EqualTo(1), "a farming place by the water still has docks");
            Assert.That(layout.Buildings.Select(b => b.Id), Has.None.EqualTo("fish-racks"));
            Assert.That(TradeGrounds.Plan(Village(SettlementTrade.Farming, Land()), SettlementTrade.Farming, Kinds, TownPlanner.PlanTown(Village(SettlementTrade.Farming, Land()), Kinds), Land(), Sea).Docks,
                Is.Empty, "no water, no docks");
        }

        [Test]
        public void StumpsAndLogPilesStandAtTheForestsEdge()
        {
            var land = Land(forest: NorthWood);
            var site = Village(SettlementTrade.Lumber, land);
            var layout = TownPlanner.PlanTown(site, Kinds);
            var grounds = TradeGrounds.Plan(site, SettlementTrade.Lumber, Kinds, layout, land, Sea);
            var stumps = grounds.Pieces.Where(p => p.Role == "stump").ToList();
            Assert.That(stumps.Count, Is.GreaterThanOrEqualTo(6));
            Assert.That(stumps.All(s => s.Placement.Centre.y > 150f), "on the forest's side of the place");
            Assert.That(stumps.Count(s => NorthWood(s.Placement.Centre.x, s.Placement.Centre.y)), Is.GreaterThanOrEqualTo(stumps.Count / 2), "most where the forest begins");
            Assert.That(grounds.Pieces.Count(p => p.Role == "log-pile"), Is.GreaterThanOrEqualTo(1));
            foreach (var p in grounds.Pieces)
            foreach (var b in layout.Buildings)
                Assert.That(TradeGrounds.Overlaps(p.Placement, b, 0f), Is.False, $"{p.Role} keeps off {b.Id}");
        }

        [Test]
        public void TheSameLandAlwaysGivesTheSameTradeGrounds()
        {
            var land = Land(CliffHeight, forest: NorthWood);
            var site = Village(SettlementTrade.Mining, land);
            var a = TradeGrounds.Plan(site, SettlementTrade.Mining, Kinds, TownPlanner.PlanTown(site, Kinds), land, Sea);
            var b = TradeGrounds.Plan(site, SettlementTrade.Mining, Kinds, TownPlanner.PlanTown(site, Kinds), land, Sea);
            Assert.That(a.Pieces.Select(p => (p.Placement.Id, p.Placement.Centre)), Is.EqualTo(b.Pieces.Select(p => (p.Placement.Id, p.Placement.Centre))));
        }

        private static void AssertDock(List<Vector3> dock, System.Func<float, float, float> height, System.Func<float, float, bool> water, float sea,
            System.Func<float, float, bool> reachable, string name = "dock")
        {
            var start = dock[0];
            Assert.That(water(start.x, start.z), Is.False, $"{name}: starts on the land");
            Assert.That(reachable(start.x, start.z), Is.True, $"{name}: from ground that can be walked");
            Assert.That(start.y - height(start.x, start.z), Is.InRange(-0.6f, 0.6f), $"{name}: level with the shore");
            var overWater = dock.Where(p => water(p.x, p.z)).ToList();
            var end = dock[dock.Count - 1];
            Assert.That(water(end.x, end.z), Is.True, $"{name}: ends out over the water");
            Assert.That(overWater.Count, Is.GreaterThanOrEqualTo(TradeGrounds.MinDockOverWater / 2f), $"{name}: long enough over the water to moor at");
            // The planner starts a dock at the first firm ground up to 14 m back across a beach (TradeGrounds.TryDock), a point every 2 m: at
            // most 8 on the sand. (It was 6 until Trapani's real beach on Sicily, 12 to 14 m wide, ticket 124.)
            Assert.That(dock.Count - overWater.Count, Is.LessThanOrEqualTo(8), $"{name}: no long walk across the beach first");
            foreach (var p in overWater)
                Assert.That(p.y - Mathf.Max(height(p.x, p.z), sea), Is.InRange(0.3f, 3.5f), $"{name}: just over the water at {p}");
        }

        // --- The continent ---------------------------------------------------------------------------------------------

        [Test]
        public void EveryPlaceOnTheContinentHasATradeThatSuitsIt()
        {
            var continent = AssetDatabase.LoadAssetAtPath<OverworldAsset>(ContinentPath);
            var source = AssetDatabase.LoadAssetAtPath<OverworldSourceAsset>(ContinentSetup.SourcePath);
            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath);
            Assert.That(continent.Settlements.Count, Is.EqualTo(ContinentLayout.Settlements.Length + 1), "rebuild the continent: every place and the guild town");
            source.heights.Refresh();
            float H(float x, float z) => source.heights.Sample(x, z, source.origin, source.AreaSize);
            bool W(float x, float z) => H(x, z) < source.rules.seaLevel || source.heights.IsPaintedWater(x, z, source.origin, source.AreaSize);
            var land = new TradeChooser.Land { HeightAt = H, IsWater = W, IsForest = environment.IsWoodland };

            foreach (var place in continent.Settlements)
            {
                if (place.style == TownStyle.GuildTown) { Assert.That(place.trade, Is.EqualTo(SettlementTrade.Auto), "the guild town lives by the guild"); continue; }
                Assert.That(place.trade, Is.Not.EqualTo(SettlementTrade.Auto), place.label);
                var set = ContinentLayout.Settlements.First(p => p.Name == place.label).Trade;
                var centre = new Vector2(place.centre.x, place.centre.z);
                var shares = TradeChooser.Measure(centre, place.radius, land);
                TestContext.WriteLine($"{place.Title}: {shares}");
                if (set != SettlementTrade.Auto) { Assert.That(place.trade, Is.EqualTo(set), $"{place.label}: set by hand"); continue; }
                switch (place.trade)
                {
                    case SettlementTrade.Fishing: Assert.That(shares.Water, Is.GreaterThanOrEqualTo(land.WaterShare), place.label); break;
                    case SettlementTrade.Mining: Assert.That(shares.Steep, Is.GreaterThanOrEqualTo(land.SteepShare), place.label); break;
                    case SettlementTrade.Lumber: Assert.That(shares.Forest, Is.GreaterThanOrEqualTo(land.ForestShare), place.label); break;
                    case SettlementTrade.Farming:
                        Assert.That(shares.Water, Is.LessThan(land.WaterShare), place.label);
                        Assert.That(shares.Steep, Is.LessThan(land.SteepShare), place.label);
                        Assert.That(shares.Forest, Is.LessThan(land.ForestShare), place.label);
                        break;
                }
            }
            var trades = continent.Settlements.Select(s => s.trade).Distinct().ToList();
            // (Lumber is not required while the sites are only moved onto Sicily's land, ticket 126: Sicily is bare of forest on the nature's patches
            // where today's sites landed. Tickets 123 and 124 place towns where each trade has its land; add Lumber back then.)
            Assert.That(trades, Is.SupersetOf(new[] { SettlementTrade.Fishing, SettlementTrade.Mining, SettlementTrade.Farming }),
                "the continent has places of the other trades");
        }

        [Test]
        public void TheContinentsTradeBuildingsStandWhereTheyBelong()
        {
            var continent = AssetDatabase.LoadAssetAtPath<OverworldAsset>(ContinentPath);
            var source = AssetDatabase.LoadAssetAtPath<OverworldSourceAsset>(ContinentSetup.SourcePath);
            source.heights.Refresh();
            float H(float x, float z) => source.heights.Sample(x, z, source.origin, source.AreaSize);
            bool W(float x, float z) => H(x, z) < source.rules.seaLevel || source.heights.IsPaintedWater(x, z, source.origin, source.AreaSize);
            var tiles = new Dictionary<TileCoord, HeightmapGround>();
            bool Walkable(float x, float z)
            {
                var tile = new TileCoord(Mathf.FloorToInt((x - continent.Origin.x) / continent.TileSize), Mathf.FloorToInt((z - continent.Origin.y) / continent.TileSize));
                if (!tiles.TryGetValue(tile, out var g)) tiles[tile] = g = continent.LoadTile(tile);
                var kind = g.KindAt(new Vec3(x, 0f, z));
                if (kind != GroundKind.Walkable) TestContext.WriteLine($"({x:0.0}, {z:0.0}) is {kind}, height {H(x, z):0.00} m, slope {TradeChooser.SlopeAt(H, x, z):0}°, water {W(x, z)}");
                return kind == GroundKind.Walkable;
            }

            // Every mining place has its mine, its back in a rock face.
            foreach (var place in continent.Settlements.Where(s => s.trade == SettlementTrade.Mining))
            {
                var centre = new Vector2(place.centre.x, place.centre.z);
                var mine = continent.Buildings.Where(b => b.kindId == "mine")
                    .OrderBy(b => Vector2.Distance(new Vector2(b.position.x, b.position.z), centre)).FirstOrDefault();
                Assert.That(mine, Is.Not.Null, $"{place.label}: a mine");
                var at = new Vector2(mine.position.x, mine.position.z);
                Assert.That(Vector2.Distance(at, centre), Is.LessThanOrEqualTo(place.radius + TradeGrounds.MineReach + 10f), $"{place.label}: its mine is near");
                TownPlanner.Axes(mine.yaw, out _, out var forward);
                var rock = Enumerable.Range(0, 5).Select(i => at - forward * (mine.footprint.y / 2f + 1f + i * 2f))
                    .Max(p => TradeChooser.SlopeAt(H, p.x, p.y));
                Assert.That(rock, Is.GreaterThanOrEqualTo(28f), $"{place.label}: the mine's back is in the rock");
            }

            // Every dock starts on ground that can be walked and runs out over the water.
            var docks = continent.Bridges.Where(b => b.label.StartsWith("Docks: ")).ToList();
            Assert.That(docks, Is.Not.Empty, "places by the water have docks");
            foreach (var dock in docks)
                AssertDock(dock.points, H, W, source.rules.seaLevel, Walkable, dock.label);
            foreach (var place in continent.Settlements.Where(s => s.trade == SettlementTrade.Fishing))
                Assert.That(docks.Any(d => d.label.StartsWith("Docks: " + place.label)), $"{place.label} fishes from docks");
        }
    }
}
