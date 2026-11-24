using System.Collections.Generic;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HunterSystem.Simulation;

namespace HunterSystem.Tests
{
    /// <summary>A bigger guild town with streets, walls and a market square (ticket 89).</summary>
    public class GuildTownTest
    {
        private static readonly Vector2 Board = new Vector2(0f, 7f);

        private static readonly List<TownPlanner.Kind> Kinds = new List<TownPlanner.Kind>
        {
            new TownPlanner.Kind("guild-hall", "hall", new Vector2(12f, 9f)), new TownPlanner.Kind("inn", "inn", new Vector2(9f, 7f)),
            new TownPlanner.Kind("shop", "shop", new Vector2(6f, 6f)), new TownPlanner.Kind("well", "well", new Vector2(2.4f, 2.4f)),
            new TownPlanner.Kind("market-hall", "market", new Vector2(9f, 7f)), new TownPlanner.Kind("chapel", "chapel", new Vector2(6f, 11f)),
            new TownPlanner.Kind("smithy", "smithy", new Vector2(7f, 6f)), new TownPlanner.Kind("stables", "stables", new Vector2(11f, 5f)),
            new TownPlanner.Kind("warehouse", "warehouse", new Vector2(10f, 8f)), new TownPlanner.Kind("workshop", "workshop", new Vector2(7f, 5f)),
            new TownPlanner.Kind("house", "house", new Vector2(6f, 5f)), new TownPlanner.Kind("cottage", "house", new Vector2(5f, 4.5f)),
            new TownPlanner.Kind("long-house", "house", new Vector2(8f, 5f)), new TownPlanner.Kind("small-cottage", "house", new Vector2(4.5f, 4f)),
            new TownPlanner.Kind("farmhouse", FarmFields.Farmhouse, new Vector2(7f, 5.5f)), new TownPlanner.Kind("barn", "barn", new Vector2(9f, 7f)),
            new TownPlanner.Kind("wall-segment", CastleWalls.Segment, new Vector2(6f, CastleWalls.Thickness)), new TownPlanner.Kind("wall-tower", CastleWalls.Tower, new Vector2(6f, 6f)),
            new TownPlanner.Kind("gate-tower", CastleWalls.GateTower, new Vector2(4f, 5.5f)), new TownPlanner.Kind("gate-arch", CastleWalls.Arch, new Vector2(7.2f, 3f)),
            new TownPlanner.Kind("lamp-post", TownProps.Lamp, new Vector2(0.5f, 0.5f)), new TownPlanner.Kind("market-stall", TownProps.Stall, new Vector2(3.2f, 2.2f)),
            new TownPlanner.Kind("crate", TownProps.Crate, new Vector2(0.9f, 0.9f)), new TownPlanner.Kind("barrel", TownProps.Barrel, new Vector2(0.85f, 0.85f)),
            new TownPlanner.Kind("sign", TownProps.Sign, new Vector2(1f, 0.4f)), new TownPlanner.Kind("bench", TownProps.Bench, new Vector2(1.7f, 0.6f)),
            new TownPlanner.Kind("fountain", TownProps.Fountain, new Vector2(4.6f, 4.6f)), new TownPlanner.Kind("fence", TownProps.Fence, new Vector2(3f, 1.2f)),
        };

        private static string RoleOf(string id) => Kinds.First(k => k.Id == id).Role;

        private static TownPlanner.Site Town() => new TownPlanner.Site
        {
            Centre = Vector2.zero, Radius = 80f, Style = TownStyle.GuildTown, SquareRadius = 15f, WallRadius = CastleWalls.RadiusFor(80f),
            HeightAt = (_, __) => 10f, Buildable = (_, __) => true, KeepClear = { (Board, 4f) },
            // The east road comes in to the square, and the north road too (the board is north of the middle, so it stops short of it).
            DistanceToRoad = (px, pz) => Mathf.Min(px > 16f ? Mathf.Abs(pz) - 4f : 1000f, pz > 20f ? Mathf.Abs(px) - 4f : 1000f),
        };

        private sealed class Planned
        {
            public TownPlanner.Site Site;
            public TownPlanner.Layout Town;
            public CastleWalls.Result Walls;
            public List<TownPlanner.Placement> Props;
        }

        private static Planned Plan()
        {
            var site = Town();
            var town = TownPlanner.PlanTown(site, Kinds);
            var walls = CastleWalls.Plan(site, town, Kinds);
            var props = TownProps.Plan(site, town, Kinds, walls.Pieces.Select(p => p.Placement).ToList());
            return new Planned { Site = site, Town = town, Walls = walls, Props = props };
        }

        private static bool Solid(string role) => role != TownProps.Lamp && role != TownProps.Stall && role != TownProps.Crate && role != TownProps.Barrel && role != TownProps.Sign &&
                                                  role != TownProps.Bench && role != TownProps.WashingLine && role != CastleWalls.Arch; // props that are walked through

        [Test]
        public void TheGuildTownIsBigWithAHallBehindTheBoardAndHousesOnStreets()
        {
            var plan = Plan();

            Assert.That(plan.Town.Buildings.Count, Is.InRange(40, 75), "about 40 to 60 buildings");
            var hall = plan.Town.Buildings.Single(b => RoleOf(b.Id) == "hall");
            Assert.That(hall.Centre.y, Is.GreaterThan(Board.y), "the hall stands north of the board");
            foreach (var role in new[] { "inn", "shop", "market", "chapel", "smithy", "well" })
                Assert.That(plan.Town.Buildings.Any(b => RoleOf(b.Id) == role), Is.True, role);
            Assert.That(plan.Town.Streets.Count(s => s.Main), Is.GreaterThanOrEqualTo(2));
            var inside = plan.Town.Buildings.Where(b => (b.Centre - plan.Site.Centre).magnitude < plan.Walls.Radius).ToList();
            Assert.That(inside.Count, Is.GreaterThanOrEqualTo(30), "the town is inside its walls");
            var houses = inside.Where(b => RoleOf(b.Id) == "house").ToList();
            Assert.That(houses.Count(b => plan.Town.Streets.Min(s => TownPlanner.DistanceToSegment(b.Centre, s.From, s.To)) < 14f), Is.GreaterThan(houses.Count / 2), "most houses stand along streets");
        }

        [Test]
        public void TheSquareHasStallsABenchAFountainAndTheBoardArrivalPointAndMiddleStayClear()
        {
            var plan = Plan();
            var stalls = plan.Props.Where(p => RoleOf(p.Id) == TownProps.Stall).ToList();

            Assert.That(stalls.Count, Is.GreaterThanOrEqualTo(4), "a market");
            Assert.That(plan.Props.Count(p => RoleOf(p.Id) == TownProps.Bench), Is.GreaterThanOrEqualTo(2));
            var fountain = plan.Props.Single(p => RoleOf(p.Id) == TownProps.Fountain);
            Assert.That(fountain.Centre.magnitude, Is.LessThan(plan.Site.SquareRadius), "the fountain is on the square");
            Assert.That(fountain.Centre.y, Is.LessThan(0f), "opposite the board");
            foreach (var stall in stalls) Assert.That(stall.Centre.magnitude, Is.LessThan(plan.Site.SquareRadius + 1f), "the stalls are on the square");

            var everything = plan.Town.Buildings.Concat(plan.Props).Concat(plan.Walls.Pieces.Select(p => p.Placement)).ToList();
            foreach (var p in everything)
            {
                Assert.That(TownPlanner.DistanceToRect(Board, p), Is.GreaterThanOrEqualTo(4f), $"{p.Id} crowds the gate board");
                Assert.That(TownPlanner.DistanceToRect(Vector2.zero, p), Is.GreaterThanOrEqualTo(3f), $"{p.Id} stands on the arrival point");
            }
            foreach (var b in plan.Town.Buildings.Where(b => RoleOf(b.Id) != "well"))
                Assert.That(TownPlanner.DistanceToRect(Vector2.zero, b), Is.GreaterThanOrEqualTo(plan.Site.SquareRadius - 0.1f), $"{b.Id} is in the square");
        }

        [Test]
        public void TheWallHasAGateOnEveryRoadInAndIsTheOnlyWayIn()
        {
            var plan = Plan();
            var blockers = plan.Walls.Pieces.Where(p => p.Role != CastleWalls.Arch).Select(p => p.Placement).ToList();

            Assert.That(plan.Walls.Gates.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(CastleWallsTest.CanGetIn(plan.Site, blockers), Is.True, "in through a gate");
            var shut = plan.Walls.Gates.Select(g =>
            {
                var o = g.At.normalized;
                return new TownPlanner.Placement("shut", g.At, Mathf.Atan2(o.x, o.y) * Mathf.Rad2Deg, new Vector2(g.HalfGap * 2f + 2f, 3.5f));
            });
            Assert.That(CastleWallsTest.CanGetIn(plan.Site, blockers.Concat(shut)), Is.False, "the gates are the only way in; gates " + string.Join(" ", plan.Walls.Gates.Select(g => $"({g.At.x:0.0},{g.At.y:0.0} h{g.HalfGap:0.0})")) + " pieces " + string.Join(" ", plan.Walls.Pieces.Where(p => p.Role != CastleWalls.Segment).Select(p => $"{p.Role[0]}{p.Role[5]}({p.Placement.Centre.x:0},{p.Placement.Centre.y:0})")));

            const int samples = 720;
            var crossings = 0;
            for (var i = 0; i < samples; i++)
            {
                var a = i * 2f * Mathf.PI / samples;
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * plan.Walls.Radius;
                if (plan.Site.DistanceToRoad(p.x, p.y) > 0f) continue;
                crossings++;
                Assert.That(blockers.Any(b => TownPlanner.Contains(b.Centre, b.Yaw, b.Footprint, p.x, p.y)), Is.False, $"the road at {p} runs into the wall");
                Assert.That(plan.Walls.Gates.Any(g => Vector2.Angle(p, g.At) * Mathf.Deg2Rad * plan.Walls.Radius <= g.HalfGap + 1.5f), Is.True, $"the road at {p} has no gate");
            }
            Assert.That(crossings, Is.GreaterThan(5));
        }

        [Test]
        public void NothingStandsOnAStreetOrInAWallOrOverlapsAnother()
        {
            var plan = Plan();
            var solid = plan.Town.Buildings.Concat(plan.Props.Where(p => Solid(RoleOf(p.Id)))).Concat(plan.Walls.Pieces.Where(p => p.Role != CastleWalls.Arch).Select(p => p.Placement)).ToList();

            for (var i = 0; i < solid.Count; i++)
            for (var j = i + 1; j < solid.Count; j++)
                if (!(IsWall(solid[i]) && IsWall(solid[j]))) // (a wall's own pieces meet end to end and at corners)
                    Assert.That(TownPlanner.Overlaps(solid[i], solid[j], 0f), Is.False, $"{solid[i].Id} at {solid[i].Centre} overlaps {solid[j].Id} at {solid[j].Centre}");
        }

        private static bool IsWall(TownPlanner.Placement p) => CastleWalls.IsWall(RoleOf(p.Id));

        // --- Both baked overworlds ---------------------------------------------------------------------------

        [TestCase("Assets/Data/Overworld/Continent.asset")]
        [TestCase("Assets/Data/Overworld/TestPatch.asset")]
        public void TheBakedGuildTownIsWalledWithGatesAndItsBoardAndMiddleAreOpen(string path)
        {
            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath);
            var overworld = AssetDatabase.LoadAssetAtPath<OverworldAsset>(path);
            Assume.That(environment != null && overworld != null && overworld.IsBaked && overworld.HasTown, "the overworld is baked");

            var centre = new Vector2(overworld.TownCentre.x, overworld.TownCentre.z);
            Assert.That(overworld.TownRadius, Is.GreaterThanOrEqualTo(55f), "the town's reach grew to fit");
            var near = overworld.Buildings.Where(b => b != null && (new Vector2(b.position.x, b.position.z) - centre).magnitude < overworld.TownRadius).ToList();
            TownPlanner.Placement Of(OverworldAsset.BuildingData b) => new TownPlanner.Placement(b.kindId, new Vector2(b.position.x, b.position.z), b.yaw, b.footprint);
            string Role(OverworldAsset.BuildingData b) => environment.Building(b.kindId)?.role;
            var blockers = near.Where(b => Role(b) == CastleWalls.Segment || Role(b) == CastleWalls.Tower || Role(b) == CastleWalls.GateTower).Select(Of).ToList();
            var arches = near.Where(b => Role(b) == CastleWalls.Arch).Select(Of).ToList();

            Assert.That(near.Count(b => !environment.Building(b.kindId).instanced), Is.GreaterThanOrEqualTo(40), "about 40 to 60 buildings");
            Assert.That(blockers.Count, Is.GreaterThan(30), "the town is walled");
            Assert.That(arches.Count, Is.GreaterThanOrEqualTo(1), "with a gate");
            var site = new TownPlanner.Site { Centre = centre };
            Assert.That(CastleWallsTest.CanGetIn(site, blockers), Is.True, "a way in");
            Assert.That(CastleWallsTest.CanGetIn(site, blockers.Concat(arches.Select(a => new TownPlanner.Placement("shut", a.Centre, a.Yaw, new Vector2(a.Footprint.x, 4f))))), Is.False, "the gates are the only way in");
            Assert.That(near.Any(b => Role(b) == TownProps.Fountain), Is.True, "a fountain on the square");
            Assert.That(near.Count(b => Role(b) == TownProps.Stall), Is.GreaterThanOrEqualTo(4), "stalls on the square");

            var ground = overworld.LoadGround();
            var board = overworld.TownCentre + new Vector3(0f, 0f, 7f);
            Assert.That(ground.KindAt(new Vec3(board.x, 0f, board.z - 2f)), Is.EqualTo(GroundKind.Walkable), "the board can be reached");
            Assert.That(ground.KindAt(new Vec3(board.x, 0f, board.z)), Is.EqualTo(GroundKind.Walkable), "the board's spot is open");
            foreach (var spot in new[] { Vector3.zero, new Vector3(2f, 0f, 0f), new Vector3(-2f, 0f, 1.5f), new Vector3(4f, 0f, 6f) })
                Assert.That(ground.KindAt(new Vec3(overworld.TownCentre.x + spot.x, 0f, overworld.TownCentre.z + spot.z)), Is.EqualTo(GroundKind.Walkable), $"the square is open at {spot}");
        }
    }
}
