using System.Collections.Generic;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>Farms and fields round villages (ticket 86): crop patches on flat dry land, barns and a mill among them, fenced pastures.</summary>
    public class FarmFieldsTest
    {
        private static readonly List<TownPlanner.Kind> Kinds = new List<TownPlanner.Kind>
        {
            new TownPlanner.Kind("inn", "inn", new Vector2(9f, 7f)), new TownPlanner.Kind("well", "well", new Vector2(2.4f, 2.4f)),
            new TownPlanner.Kind("house", "house", new Vector2(6f, 5f)), new TownPlanner.Kind("barn", "barn", new Vector2(9f, 7f)),
            new TownPlanner.Kind("granary", "granary", new Vector2(6f, 6f)),
            new TownPlanner.Kind("wheat-field", FarmFields.Wheat, new Vector2(18f, 12f)), new TownPlanner.Kind("vegetable-field", FarmFields.Vegetables, new Vector2(12f, 10f)),
            new TownPlanner.Kind("orchard", FarmFields.Orchard, new Vector2(16f, 16f)), new TownPlanner.Kind("pasture", FarmFields.Pasture, new Vector2(22f, 16f)),
            new TownPlanner.Kind("farmhouse", FarmFields.Farmhouse, new Vector2(7f, 5.5f)), new TownPlanner.Kind("windmill", FarmFields.Windmill, new Vector2(5.5f, 5.5f)),
            new TownPlanner.Kind("fence", TownProps.Fence, new Vector2(3f, 1.2f)),
        };

        private static string RoleOf(string id) => Kinds.First(k => k.Id == id).Role;

        private static TownPlanner.Site Village(float x = 0f, float z = 0f, TownStyle style = TownStyle.Village) => new TownPlanner.Site
        {
            Centre = new Vector2(x, z), Radius = 40f, Style = style, SquareRadius = 7f, HeightAt = (_, __) => 10f, Buildable = (_, __) => true,
        };

        private static (TownPlanner.Layout town, List<TradeGrounds.Piece> farm) Farm(TownPlanner.Site site, SettlementTrade trade = SettlementTrade.Farming)
        {
            var town = TownPlanner.PlanTown(site, Kinds);
            return (town, FarmFields.Plan(site, town, Kinds, trade));
        }

        private static IEnumerable<Vector2> Samples(TownPlanner.Placement p) => TownPlanner.Corners(p, 0f).Append(p.Centre);

        [Test]
        public void AFarmingPlaceHasFieldsOfEveryKindAndAMillAndOtherPlacesFewerFieldsAndNoMill()
        {
            var (_, farming) = Farm(Village());
            var (_, lumber) = Farm(Village(), SettlementTrade.Lumber);

            foreach (var role in FarmFields.FieldRoles) Assert.That(farming.Any(p => p.Role == role), Is.True, $"a farming place has {role}");
            Assert.That(farming.Count(p => FarmFields.IsField(p.Role)), Is.GreaterThanOrEqualTo(7));
            Assert.That(farming.Count(p => p.Role == FarmFields.Windmill), Is.EqualTo(1), "a farming village has a windmill");
            Assert.That(lumber.Count(p => FarmFields.IsField(p.Role)), Is.InRange(1, 4), "other places have a few");
            Assert.That(lumber.Any(p => p.Role == FarmFields.Windmill), Is.False, "the mill is for farming places");
        }

        [Test]
        public void BarnsAndFarmhousesStandAmongTheFields()
        {
            var (_, farm) = Farm(Village());
            var fields = farm.Where(p => FarmFields.IsField(p.Role)).Select(p => p.Placement).ToList();

            var buildings = farm.Where(p => p.Role == "barn" || p.Role == FarmFields.Farmhouse).ToList();
            Assert.That(buildings.Count, Is.GreaterThanOrEqualTo(3));
            foreach (var building in buildings)
                Assert.That(fields.Min(f => (f.Centre - building.Placement.Centre).magnitude), Is.LessThan(35f), $"{building.Role} is among the fields");
        }

        [Test]
        public void TheSameLandGivesTheSameFarmEveryTimeAndNothingOverlaps()
        {
            var (town, first) = Farm(Village(120f, -40f));
            var (_, again) = Farm(Village(120f, -40f));

            Assert.That(again.Select(p => (p.Role, p.Placement.Centre, p.Placement.Yaw)), Is.EqualTo(first.Select(p => (p.Role, p.Placement.Centre, p.Placement.Yaw))));
            var all = town.Buildings.Concat(first.Select(p => p.Placement)).ToList();
            for (var i = 0; i < all.Count; i++)
            for (var j = i + 1; j < all.Count; j++)
                Assert.That(TownPlanner.Overlaps(all[i], all[j], 0f), Is.False, $"{all[i].Id} at {all[i].Centre} overlaps {all[j].Id} at {all[j].Centre}");
        }

        [Test]
        public void FieldsStayOutsideThePlaceAndOffItsStreets()
        {
            var site = Village();
            var (town, farm) = Farm(site);

            Assert.That(farm, Is.Not.Empty);
            foreach (var piece in farm)
            {
                foreach (var p in Samples(piece.Placement))
                {
                    Assert.That((p - site.Centre).magnitude, Is.GreaterThan(site.Radius - 0.5f), $"{piece.Role} inside the place");
                    foreach (var street in town.Streets)
                        Assert.That(TownPlanner.DistanceToSegment(p, street.From, street.To), Is.GreaterThan(street.HalfWidth));
                }
            }
        }

        [Test]
        public void FieldsKeepOffRoadsWaterAndSteepGround()
        {
            var site = Village();
            site.DistanceToRoad = (x, z) => Mathf.Abs(z - 5f) - 3f; // a road along the X axis, 6 m wide
            site.Buildable = (x, z) => !(x > 50f && z > 0f); // water in the north-east
            site.HeightAt = (x, z) => x < -45f ? 10f + (-45f - x) * 0.5f : 10f; // a steep hillside in the west

            var (_, farm) = Farm(site);

            Assert.That(farm.Count(p => FarmFields.IsField(p.Role)), Is.GreaterThanOrEqualTo(5), "there is still room");
            foreach (var piece in farm)
            {
                var heights = new List<float>();
                foreach (var p in Samples(piece.Placement))
                {
                    Assert.That(site.DistanceToRoad(p.x, p.y), Is.GreaterThan(1f), $"{piece.Role} at {piece.Placement.Centre} on the road");
                    Assert.That(site.Buildable(p.x, p.y), Is.True, $"{piece.Role} at {piece.Placement.Centre} in the water");
                    heights.Add(site.HeightAt(p.x, p.y));
                }
                if (FarmFields.IsField(piece.Role)) Assert.That(heights.Max() - heights.Min(), Is.LessThanOrEqualTo(FarmFields.MaxRise), $"{piece.Role} on a slope");
            }
        }

        [Test]
        public void EveryPastureIsFencedWithAGate()
        {
            var (_, farm) = Farm(Village());
            var pastures = farm.Where(p => p.Role == FarmFields.Pasture).Select(p => p.Placement).ToList();
            var fences = farm.Where(p => p.Role == TownProps.Fence).Select(p => p.Placement).ToList();

            Assert.That(pastures, Is.Not.Empty);
            foreach (var pasture in pastures)
            {
                var near = fences.Where(f => TownPlanner.DistanceToRect(f.Centre, pasture) < 3f).ToList();
                Assert.That(near.Count, Is.GreaterThanOrEqualTo(8), "a fence runs most of the way round");
                var perimeter = 2f * (pasture.Footprint.x + pasture.Footprint.y);
                Assert.That(near.Count * 3f, Is.LessThan(perimeter + 20f).And.GreaterThan(perimeter * 0.5f));
                Assert.That(near.Count * 3f, Is.LessThan(perimeter + 8f), "with a gap left for the gate");
            }
        }

        [Test]
        public void TheGuildTownAndAnEmptyKindListGetNoFarmland()
        {
            Assert.That(Farm(Village(0f, 0f, TownStyle.GuildTown)).farm, Is.Empty);
            var site = Village();
            Assert.That(FarmFields.Plan(site, TownPlanner.PlanTown(site, Kinds), new List<TownPlanner.Kind>(), SettlementTrade.Farming), Is.Empty);
        }

        [Test]
        public void TheEnvironmentHasFieldKindsThatAreWalkedThroughAndInstancedAndBuildingsThatBlock()
        {
            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath);
            Assume.That(environment, Is.Not.Null);

            foreach (var role in FarmFields.FieldRoles)
            {
                var kind = environment.buildings.FirstOrDefault(b => b != null && b.role == role);
                Assert.That(kind, Is.Not.Null, role);
                Assert.That(kind.walkable && kind.instanced, Is.True, $"{kind.id}: crops are for looks");
                Assert.That(AssetDatabase.GetLabels(kind.mesh), Has.Member(EnvironmentArtSetup.AiLabel));
            }
            foreach (var role in new[] { FarmFields.Windmill, FarmFields.Farmhouse })
            {
                var kind = environment.buildings.FirstOrDefault(b => b != null && b.role == role);
                Assert.That(kind, Is.Not.Null, role);
                Assert.That(kind.walkable, Is.False, $"{kind.id} blocks like a footprint");
            }
        }

        [Test]
        public void NatureIsClearedFromUnderEveryFieldOfTheBakedContinent()
        {
            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath);
            var overworld = AssetDatabase.LoadAssetAtPath<OverworldAsset>("Assets/Data/Overworld/Continent.asset");
            Assume.That(environment != null && overworld != null && overworld.IsBaked, "the continent is baked");

            var fields = overworld.Buildings.Where(b => b != null && FarmFields.IsField(environment.Building(b.kindId)?.role)).ToList();
            Assume.That(fields, Is.Not.Empty, "the continent has fields");
            var world = OverworldScene.ScatterWorld(environment, overworld);
            foreach (var field in fields)
                foreach (var corner in TownPlanner.Corners(new TownPlanner.Placement(field.kindId, new Vector2(field.position.x, field.position.z), field.yaw, field.footprint), 0f))
                    Assert.That(world.Clear.Any(c => (new Vector2(c.X, c.Z) - corner).magnitude <= c.Radius), Is.True, $"{field.kindId} at {field.position}: nature may grow in its corner");
        }
    }
}
