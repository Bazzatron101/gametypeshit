using System.Collections.Generic;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>The life round the buildings (ticket 87): lamps, stalls, crates, signs, carts, fences, placed by rules and never in the way.</summary>
    public class TownPropsTest
    {
        private static readonly Vector2 Board = new Vector2(0f, 7f);

        private static List<TownPlanner.Kind> Kinds() => new List<TownPlanner.Kind>
        {
            new TownPlanner.Kind("hall", "hall", new Vector2(12f, 9f)), new TownPlanner.Kind("inn", "inn", new Vector2(9f, 7f)),
            new TownPlanner.Kind("shop", "shop", new Vector2(6f, 6f)), new TownPlanner.Kind("house", "house", new Vector2(6f, 5f)),
            new TownPlanner.Kind("cottage", "house", new Vector2(5f, 4.5f)), new TownPlanner.Kind("well", "well", new Vector2(2.4f, 2.4f)),
            new TownPlanner.Kind("smithy", "smithy", new Vector2(7f, 6f)), new TownPlanner.Kind("warehouse", "warehouse", new Vector2(10f, 8f)),
            new TownPlanner.Kind("stables", "stables", new Vector2(11f, 5f)), new TownPlanner.Kind("barn", "barn", new Vector2(9f, 7f)),
            new TownPlanner.Kind("market-hall", "market", new Vector2(9f, 7f)), new TownPlanner.Kind("chapel", "chapel", new Vector2(6f, 11f)),
            new TownPlanner.Kind("lamp-post", TownProps.Lamp, new Vector2(0.5f, 0.5f)), new TownPlanner.Kind("market-stall", TownProps.Stall, new Vector2(3.2f, 2.2f)),
            new TownPlanner.Kind("cart", TownProps.Cart, new Vector2(1.8f, 2.8f)), new TownPlanner.Kind("crate", TownProps.Crate, new Vector2(0.9f, 0.9f)),
            new TownPlanner.Kind("barrel", TownProps.Barrel, new Vector2(0.85f, 0.85f)), new TownPlanner.Kind("sign", TownProps.Sign, new Vector2(1f, 0.4f)),
            new TownPlanner.Kind("bench", TownProps.Bench, new Vector2(1.7f, 0.6f)), new TownPlanner.Kind("washing-line", TownProps.WashingLine, new Vector2(3f, 0.4f)),
            new TownPlanner.Kind("fence", TownProps.Fence, new Vector2(3f, 1.2f)),
        };

        private static TownPlanner.Site Site(float x = 0f, float z = 0f, TownStyle style = TownStyle.GuildTown) => new TownPlanner.Site
        {
            Centre = new Vector2(x, z), Radius = 60f, Style = style, SquareRadius = 12f, HeightAt = (_, __) => 10f, Buildable = (_, __) => true,
            KeepClear = { (new Vector2(x, z) + Board, 4f) },
        };

        private static (TownPlanner.Layout layout, List<TownPlanner.Placement> props) Town(TownPlanner.Site site = null, List<TownPlanner.Kind> kinds = null)
        {
            site ??= Site();
            kinds ??= Kinds();
            var layout = TownPlanner.PlanTown(site, kinds);
            return (layout, TownProps.Plan(site, layout, kinds));
        }

        private static IEnumerable<TownPlanner.Placement> Of(IEnumerable<TownPlanner.Placement> props, string role) =>
            props.Where(p => Kinds().First(k => k.Id == p.Id).Role == role);

        [Test]
        public void TheSameTownGetsTheSamePropsEveryTime()
        {
            var first = Town().props;
            var again = Town().props;

            Assert.That(first.Count, Is.GreaterThan(20), "a town is dressed");
            Assert.That(again.Select(p => (p.Id, p.Centre, p.Yaw)), Is.EqualTo(first.Select(p => (p.Id, p.Centre, p.Yaw))));
        }

        [Test]
        public void NoPropStandsOnAStreetInADoorwayOrInABuilding()
        {
            foreach (var style in new[] { TownStyle.GuildTown, TownStyle.Village })
            foreach (var x in new[] { 0f, 37f, -120f, 410f })
            {
                var (layout, props) = Town(Site(x, x / 2f, style));
                Assert.That(props, Is.Not.Empty);
                foreach (var prop in props)
                {
                    foreach (var corner in TownPlanner.Corners(prop, 0f).Append(prop.Centre))
                    foreach (var street in layout.Streets)
                        Assert.That(TownPlanner.DistanceToSegment(corner, street.From, street.To), Is.GreaterThanOrEqualTo(street.HalfWidth), $"{prop.Id} at {prop.Centre} is on a street");
                    foreach (var building in layout.Buildings)
                    {
                        Assert.That(TownPlanner.Overlaps(prop, building, 0f), Is.False, $"{prop.Id} at {prop.Centre} is inside {building.Id}");
                        Assert.That(TownPlanner.Overlaps(prop, TownProps.Doorway(building), 0f), Is.False, $"{prop.Id} at {prop.Centre} is in {building.Id}'s doorway");
                    }
                }
            }
        }

        [Test]
        public void TheBoardAndTheSquaresMiddleStayClear()
        {
            var (_, props) = Town();

            foreach (var prop in props)
            {
                Assert.That(TownPlanner.DistanceToRect(Board, prop), Is.GreaterThanOrEqualTo(4f), $"{prop.Id} crowds the gate board");
                Assert.That(prop.Centre.magnitude, Is.GreaterThan(4f), $"{prop.Id} stands where players arrive");
            }
        }

        [Test]
        public void PropsDoNotPileOnEachOther()
        {
            var (_, props) = Town();

            for (var i = 0; i < props.Count; i++)
            for (var j = i + 1; j < props.Count; j++)
                Assert.That(TownPlanner.Overlaps(props[i], props[j], 0f), Is.False, $"{props[i].Id} at {props[i].Centre} overlaps {props[j].Id} at {props[j].Centre}");
        }

        [Test]
        public void LampsLineTheStreets()
        {
            var (layout, props) = Town();
            var lamps = Of(props, TownProps.Lamp).ToList();

            Assert.That(lamps.Count, Is.GreaterThanOrEqualTo(layout.Streets.Count));
            foreach (var lamp in lamps)
                Assert.That(layout.Streets.Min(s => TownPlanner.DistanceToSegment(lamp.Centre, s.From, s.To) - s.HalfWidth), Is.LessThan(1.2f), "a lamp stands at a street's edge");
            foreach (var street in layout.Streets.Where(s => (s.To - s.From).magnitude > 30f))
                Assert.That(lamps.Count(l => TownPlanner.DistanceToSegment(l.Centre, street.From, street.To) < street.HalfWidth + 1f), Is.GreaterThanOrEqualTo(2), "a long street has several");
        }

        [Test]
        public void EachInnAndShopHasASignAndStoresHaveCratesAndBarrels()
        {
            var (layout, props) = Town();
            var kinds = Kinds();
            string RoleOf(TownPlanner.Placement b) => kinds.First(k => k.Id == b.Id).Role;

            var signed = layout.Buildings.Where(b => RoleOf(b) == "inn" || RoleOf(b) == "shop").ToList();
            Assert.That(signed, Is.Not.Empty);
            foreach (var building in signed)
                Assert.That(Of(props, TownProps.Sign).Any(s => (s.Centre - building.Centre).magnitude < building.Footprint.magnitude / 2f + 2.5f), Is.True, $"{building.Id} has a sign");

            var stores = layout.Buildings.Where(b => RoleOf(b) == "warehouse" || RoleOf(b) == "shop").ToList();
            Assert.That(stores, Is.Not.Empty);
            Assert.That(Of(props, TownProps.Crate).Concat(Of(props, TownProps.Barrel)).Count(c => stores.Any(s => (c.Centre - s.Centre).magnitude < s.Footprint.magnitude / 2f + 2.5f)), Is.GreaterThan(0), "crates and barrels by the stores");
        }

        [Test]
        public void TheSquareHasStallsAndBenchesAndYardsAreFenced()
        {
            var (layout, props) = Town();

            Assert.That(Of(props, TownProps.Stall).Count(), Is.GreaterThanOrEqualTo(3), "a market square");
            Assert.That(Of(props, TownProps.Bench), Is.Not.Empty);
            foreach (var stall in Of(props, TownProps.Stall)) Assert.That(stall.Centre.magnitude, Is.LessThan(12f), "on the square");
            var fences = Of(props, TownProps.Fence).ToList();
            Assert.That(fences.Count, Is.GreaterThan(5), "fences round gardens and yards");
            foreach (var building in layout.Buildings)
                Assert.That(fences.Any(f => TownPlanner.Overlaps(f, TownProps.Doorway(building), 0f)), Is.False, "the gate gap in front of every door stays open");
        }

        [Test]
        public void PropsKeepToBuildableFlatGroundInsideTheTown()
        {
            var site = Site();
            site.Buildable = (x, z) => x < 8f; // water to the east
            site.Radius = 45f;

            var layout = TownPlanner.PlanTown(site, Kinds());
            var props = TownProps.Plan(site, layout, Kinds());

            Assert.That(props, Is.Not.Empty);
            foreach (var prop in props)
            {
                foreach (var corner in TownPlanner.Corners(prop, 0f)) Assert.That(corner.x, Is.LessThan(8f), $"{prop.Id} on the water");
                Assert.That(prop.Centre.magnitude, Is.LessThan(45f));
            }
        }

        [Test]
        public void SmallPropsAreInstancedWalkThroughsAndOnlyTheFenceBlocks()
        {
            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath);
            Assume.That(environment, Is.Not.Null, "the environment is made by the art setup");

            foreach (var role in TownProps.Roles)
            {
                var kind = environment.buildings.FirstOrDefault(b => b != null && b.role == role);
                Assert.That(kind, Is.Not.Null, $"a '{role}' prop");
                Assert.That(kind.instanced, Is.True, $"{kind.id} is drawn instanced");
                Assert.That(kind.walkable, Is.EqualTo(role != TownProps.Fence && role != TownProps.Fountain), $"{kind.id}: only fences and the fountain block");
                Assert.That(kind.materials.All(m => m != null && m.enableInstancing), Is.True, $"{kind.id}'s materials allow instancing");
                Assert.That(AssetDatabase.GetLabels(kind.mesh), Has.Member(EnvironmentArtSetup.AiLabel), $"{kind.id}'s mesh is labelled AI");
            }
        }
    }
}
