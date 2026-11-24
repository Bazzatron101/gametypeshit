using System.Collections.Generic;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>Castles with walls, a gatehouse and a town inside (ticket 88).</summary>
    public class CastleWallsTest
    {
        private static readonly List<TownPlanner.Kind> Kinds = new List<TownPlanner.Kind>
        {
            new TownPlanner.Kind("keep", "keep", new Vector2(14f, 14f)), new TownPlanner.Kind("inn", "inn", new Vector2(9f, 7f)),
            new TownPlanner.Kind("market-hall", "market", new Vector2(9f, 7f)), new TownPlanner.Kind("smithy", "smithy", new Vector2(7f, 6f)),
            new TownPlanner.Kind("chapel", "chapel", new Vector2(6f, 11f)), new TownPlanner.Kind("stables", "stables", new Vector2(11f, 5f)),
            new TownPlanner.Kind("warehouse", "warehouse", new Vector2(10f, 8f)),
            new TownPlanner.Kind("house", "house", new Vector2(6f, 5f)), new TownPlanner.Kind("cottage", "house", new Vector2(5f, 4.5f)),
            new TownPlanner.Kind("farmhouse", FarmFields.Farmhouse, new Vector2(7f, 5.5f)), new TownPlanner.Kind("barn", "barn", new Vector2(9f, 7f)),
            new TownPlanner.Kind("wall-segment", CastleWalls.Segment, new Vector2(6f, CastleWalls.Thickness)), new TownPlanner.Kind("wall-tower", CastleWalls.Tower, new Vector2(6f, 6f)),
            new TownPlanner.Kind("gate-tower", CastleWalls.GateTower, new Vector2(4f, 5.5f)), new TownPlanner.Kind("gate-arch", CastleWalls.Arch, new Vector2(7.2f, 3f)),
        };

        private static string RoleOf(string id) => Kinds.First(k => k.Id == id).Role;

        private static TownPlanner.Site Castle(float x = 0f, float z = 0f) => new TownPlanner.Site
        {
            Centre = new Vector2(x, z), Radius = 66f, Style = TownStyle.Castle, SquareRadius = 12f, WallRadius = CastleWalls.RadiusFor(66f),
            HeightAt = (_, __) => 10f, Buildable = (_, __) => true,
            // Roads that reach the castle from the east, the west and the north, and stop short of the keep.
            DistanceToRoad = (px, pz) => Mathf.Min(Mathf.Abs(px - x) > 14f ? Mathf.Abs(pz - z) - 3f : 1000f, pz - z > 14f ? Mathf.Abs(px - x) - 3f : 1000f),
        };

        private static (TownPlanner.Layout town, CastleWalls.Result walls) Plan(TownPlanner.Site site)
        {
            var town = TownPlanner.PlanTown(site, Kinds);
            return (town, CastleWalls.Plan(site, town, Kinds));
        }

        private static bool Blocks(string role) => role == CastleWalls.Segment || role == CastleWalls.Tower || role == CastleWalls.GateTower;

        private static IEnumerable<TownPlanner.Placement> Blockers(CastleWalls.Result walls) => walls.Pieces.Where(p => Blocks(p.Role)).Select(p => p.Placement);

        /// <summary>Whether a walker starting outside the wall can reach the keep's spot, over a metre grid, with the wall (and the extra blocks) in the way.</summary>
        internal static bool CanGetIn(TownPlanner.Site site, IEnumerable<TownPlanner.Placement> blockers)
        {
            var blocks = blockers.ToList();
            const float cell = 1f;
            var half = 70;
            bool Blocked(int i, int j)
            {
                var x = site.Centre.x + i * cell;
                var z = site.Centre.y + j * cell;
                foreach (var b in blocks) if (TownPlanner.Contains(b.Centre, b.Yaw, b.Footprint, x, z)) return true;
                return false;
            }
            var seen = new HashSet<(int, int)>();
            var queue = new Queue<(int, int)>();
            queue.Enqueue((-half, -half));
            seen.Add((-half, -half));
            while (queue.Count > 0)
            {
                var (i, j) = queue.Dequeue();
                if (i == 0 && j == 0) return true;
                foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    var n = (i + di, j + dj);
                    if (n.Item1 < -half || n.Item1 > half || n.Item2 < -half || n.Item2 > half || seen.Contains(n) || Blocked(n.Item1, n.Item2)) continue;
                    seen.Add(n);
                    queue.Enqueue(n);
                }
            }
            return false;
        }

        private static IEnumerable<TownPlanner.Placement> ShutGates(CastleWalls.Result walls) =>
            walls.Gates.Select(g =>
            {
                var out2 = (g.At - Vector2.zero).normalized; // (g.At is on the wall itself)
                return new TownPlanner.Placement("gate-shut", g.At, Mathf.Atan2(out2.x, out2.y) * Mathf.Rad2Deg, new Vector2(g.HalfGap * 2f + 2f, 3.5f));
            });

        [Test]
        public void TheWallClosesTheRingAndTheGatesAreTheOnlyWayIn()
        {
            var site = Castle();
            var (_, walls) = Plan(site);

            Assert.That(walls.Gates.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(CanGetIn(site, Blockers(walls)), Is.True, "in through a gate");
            Assert.That(CanGetIn(site, Blockers(walls).Concat(ShutGates(walls))), Is.False, "with the gates shut there is no other way");
        }

        [Test]
        public void ACastleOnASlopeOrByTheWaterStillClosesItsRing()
        {
            var site = Castle();
            site.HeightAt = (x, z) => 10f + x * 0.35f + z * 0.2f; // a steep hillside
            site.Buildable = (x, z) => x < 30f; // water to the east

            var (_, walls) = Plan(site);

            Assert.That(CanGetIn(site, Blockers(walls).Concat(ShutGates(walls))), Is.False);
            Assert.That(Blockers(walls).Count(), Is.GreaterThan(30), "the whole ring stands");
        }

        [Test]
        public void EveryRoadIntoTheCastlePassesThroughAGateAndNoWallCutsARoad()
        {
            var site = Castle();
            var (town, walls) = Plan(site);
            var blockers = Blockers(walls).ToList();

            const int samples = 720;
            var crossings = 0;
            for (var i = 0; i < samples; i++)
            {
                var a = i * 2f * Mathf.PI / samples;
                var p = site.Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * walls.Radius;
                if (site.DistanceToRoad(p.x, p.y) > 0f) continue;
                crossings++;
                Assert.That(blockers.Any(b => TownPlanner.Contains(b.Centre, b.Yaw, b.Footprint, p.x, p.y)), Is.False, $"the road at {p} runs through a wall");
                Assert.That(walls.Gates.Any(g => Vector2.Angle(p - site.Centre, g.At - site.Centre) * Mathf.Deg2Rad * walls.Radius <= g.HalfGap + 1.5f), Is.True, $"the road at {p} has no gate");
            }
            Assert.That(crossings, Is.GreaterThan(10));
            foreach (var street in town.Streets.Where(s => s.Main))
            {
                var dir = (street.To - street.From).normalized;
                Assert.That(walls.Gates.Any(g => Vector2.Angle(dir, g.At - site.Centre) * Mathf.Deg2Rad * walls.Radius <= g.HalfGap + 4f), Is.True, "every main street meets the wall at a gate");
            }
            foreach (var b in blockers)
                foreach (var corner in TownPlanner.Corners(b, 0f).Append(b.Centre))
                    Assert.That(site.DistanceToRoad(corner.x, corner.y), Is.GreaterThan(0f), $"{b.Id} at {b.Centre} on the road");
        }

        [Test]
        public void ThereAreTowersAtTheCornersAndOnLongRunsAndTwoAtEveryGate()
        {
            var site = Castle();
            var (_, walls) = Plan(site);

            Assert.That(walls.Pieces.Count(p => p.Role == CastleWalls.Tower), Is.GreaterThanOrEqualTo(CastleWalls.CornerCount));
            Assert.That(walls.Pieces.Count(p => p.Role == CastleWalls.GateTower), Is.EqualTo(walls.Gates.Count * 2));
            Assert.That(walls.Pieces.Count(p => p.Role == CastleWalls.Arch), Is.EqualTo(walls.Gates.Count));
            var towers = walls.Pieces.Where(p => p.Role == CastleWalls.Tower || p.Role == CastleWalls.GateTower).Select(p => p.Placement.Centre).ToList();
            foreach (var segment in walls.Pieces.Where(p => p.Role == CastleWalls.Segment))
                Assert.That(towers.Min(t => (t - segment.Placement.Centre).magnitude), Is.LessThan(CastleWalls.LongRun), "no long stretch of wall without a tower");
        }

        [Test]
        public void TheTownStandsInsideTheWallAndCottagesAndFarmsOutsideItAndNothingInTheWay()
        {
            var site = Castle();
            var (town, walls) = Plan(site);
            string Role(TownPlanner.Placement b) => RoleOf(b.Id);

            Assert.That(town.Buildings.Single(b => Role(b) == "keep").Centre, Is.EqualTo(site.Centre), "the keep is in the middle");
            foreach (var role in new[] { "market", "smithy", "inn" })
                Assert.That(town.Buildings.Any(b => Role(b) == role && TownPlanner.Corners(b, 0f).All(c => (c - site.Centre).magnitude < walls.Radius - 3f)), Is.True, $"a {role} inside the walls: " + string.Join(", ", town.Buildings.Select(b => $"{b.Id}@{(b.Centre - site.Centre).magnitude:0}")));
            Assert.That(town.Buildings.Count(b => Role(b) == "house" && (b.Centre - site.Centre).magnitude < walls.Radius - 3f), Is.GreaterThanOrEqualTo(4), "houses inside");
            var outside = town.Buildings.Where(b => (b.Centre - site.Centre).magnitude > walls.Radius).ToList();
            Assert.That(outside.Count, Is.GreaterThanOrEqualTo(3), "cottages and farms round the walls");
            Assert.That(outside.All(b => Role(b) == "house" || Role(b) == FarmFields.Farmhouse || Role(b) == "barn"), Is.True);
            foreach (var building in town.Buildings)
            {
                var inside = TownPlanner.Corners(building, 0f).All(c => (c - site.Centre).magnitude < walls.Radius - 2f);
                var beyond = TownPlanner.Corners(building, 0f).All(c => (c - site.Centre).magnitude > walls.Radius + 2f);
                Assert.That(inside || beyond, Is.True, $"{building.Id} at {building.Centre} straddles the wall");
                foreach (var blocker in Blockers(walls)) Assert.That(TownPlanner.Overlaps(building, blocker, 0f), Is.False, $"{building.Id} at {building.Centre} is in the wall");
            }
        }

        [Test]
        public void WallPiecesDoNotOverlapEachOtherAndTheSameLandGivesTheSameWall()
        {
            var site = Castle(80f, -30f);
            var (_, walls) = Plan(site);
            var (_, again) = Plan(Castle(80f, -30f));

            var solid = Blockers(walls).ToList();
            for (var i = 0; i < solid.Count; i++)
            for (var j = i + 1; j < solid.Count; j++)
                if (solid[i].Id == solid[j].Id) // (a corner tower hides the first metres of the next side's wall, so like is compared with like)
                Assert.That(TownPlanner.Overlaps(solid[i], solid[j], -0.3f), Is.False, $"{solid[i].Id} at {solid[i].Centre} overlaps {solid[j].Id} at {solid[j].Centre}");
            Assert.That(again.Pieces.Select(p => (p.Role, p.Placement.Centre, p.Placement.Yaw)), Is.EqualTo(walls.Pieces.Select(p => (p.Role, p.Placement.Centre, p.Placement.Yaw))));
        }

        [Test]
        public void ATownWithoutAWallGetsNone()
        {
            var site = Castle();
            site.WallRadius = 0f;

            Assert.That(CastleWalls.Plan(site, TownPlanner.PlanTown(site, Kinds), Kinds).Pieces, Is.Empty);
        }

        [Test]
        public void TheWallKindsBlockExceptTheLintelAndAreInstancedAndLabelledAI()
        {
            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath);
            Assume.That(environment, Is.Not.Null);

            foreach (var role in CastleWalls.Roles)
            {
                var kind = environment.buildings.FirstOrDefault(b => b != null && b.role == role);
                Assert.That(kind, Is.Not.Null, role);
                Assert.That(kind.instanced, Is.True, $"{kind.id} is drawn instanced");
                Assert.That(kind.walkable, Is.EqualTo(role == CastleWalls.Arch), $"{kind.id}: walls block, the lintel is walked under");
                Assert.That(AssetDatabase.GetLabels(kind.mesh), Has.Member(EnvironmentArtSetup.AiLabel));
            }
            var keep = environment.buildings.First(b => b != null && b.role == "keep");
            Assert.That(keep.footprint.x, Is.GreaterThanOrEqualTo(13f), "a bigger keep");
        }

        [Test]
        public void EveryCastleOfTheBakedContinentIsWalledWithGatesAndNothingElseGetsIn()
        {
            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath);
            var overworld = AssetDatabase.LoadAssetAtPath<OverworldAsset>("Assets/Data/Overworld/Continent.asset");
            Assume.That(environment != null && overworld != null && overworld.IsBaked, "the continent is baked");

            var castles = overworld.Settlements.Where(s => s.style == TownStyle.Castle).ToList();
            Assume.That(castles, Is.Not.Empty);
            foreach (var castle in castles)
            {
                var centre = new Vector2(castle.centre.x, castle.centre.z);
                var near = overworld.Buildings.Where(b => b != null && (new Vector2(b.position.x, b.position.z) - centre).magnitude < castle.radius).ToList();
                TownPlanner.Placement Of(OverworldAsset.BuildingData b) => new TownPlanner.Placement(b.kindId, new Vector2(b.position.x, b.position.z), b.yaw, b.footprint);
                string Role(OverworldAsset.BuildingData b) => environment.Building(b.kindId)?.role;
                var blockers = near.Where(b => Role(b) == CastleWalls.Segment || Role(b) == CastleWalls.Tower || Role(b) == CastleWalls.GateTower).Select(Of).ToList();
                var arches = near.Where(b => Role(b) == CastleWalls.Arch).Select(Of).ToList();

                Assert.That(blockers.Count, Is.GreaterThan(30), $"{castle.label} is walled");
                Assert.That(arches.Count, Is.GreaterThanOrEqualTo(1), $"{castle.label} has a gate");
                var site = new TownPlanner.Site { Centre = centre };
                Assert.That(CanGetIn(site, blockers), Is.True, $"{castle.label}: a way in");
                var shut = arches.Select(a => new TownPlanner.Placement("shut", a.Centre, a.Yaw, new Vector2(a.Footprint.x, 4f)));
                Assert.That(CanGetIn(site, blockers.Concat(shut)), Is.False, $"{castle.label}: the gates are the only way in");
            }
        }
    }
}
