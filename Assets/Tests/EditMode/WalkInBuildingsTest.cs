using System.Collections.Generic;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Buildings you walk into and shopkeepers who sell (ticket 172): the bake writes each building's walls, door gap, floor and big furniture into
    /// the ground, so a hunter walks in through the door and not through a wall and a bot finds the way in; every building has a door and a
    /// floor, no furniture blocks the door or the counter, an inside is the same every time; and a business sells at its own prices, refuses with
    /// too little gold or a full bag, and is shut at night.
    /// </summary>
    public class WalkInBuildingsTest
    {
        private const float Cell = 250f / 256f; // the baked tiles' cell
        private const int Cells = 64;
        private static readonly PlayerId P = new PlayerId(1);

        private static OverworldAsset.BuildingData Building(string role, Vector2 footprint, float yaw, Vector2 at) => new OverworldAsset.BuildingData
        {
            kindId = role, role = role, footprint = footprint, yaw = yaw, position = new Vector3(at.x, 10f, at.y), settlement = "Testa", key = role,
        };

        /// <summary>Flat ground round <paramref name="building"/> with it baked in, as the bake writes a tile.</summary>
        private static HeightmapGround Baked(params OverworldAsset.BuildingData[] buildings)
        {
            var heights = Enumerable.Repeat(10f, (Cells + 1) * (Cells + 1)).ToArray();
            var plans = OverworldTools.InteriorPlans(buildings);
            OverworldTools.LevelFloors(heights, Cells + 1, 0f, 0f, Cell, buildings, plans);
            var kinds = GroundBake.Classify(heights, Cells, Cells, Cell, new GroundRules { seaLevel = -100f });
            OverworldTools.BlockBuildings(kinds, Cells, Cells, 0f, 0f, Cell, buildings, plans);
            return new HeightmapGround(0f, 0f, Cell, Cells, Cells, heights, kinds);
        }

        private static readonly Vector2 Middle = new Vector2(Cells * Cell / 2f, Cells * Cell / 2f);

        private static IEnumerable<(string role, Vector2 footprint)> Kinds() => new[]
        {
            ("house", new Vector2(6f, 5f)), ("house", new Vector2(4.5f, 4f)), ("inn", new Vector2(9f, 7f)), ("smithy", new Vector2(7f, 6f)), ("shop", new Vector2(6f, 6f)),
            ("chapel", new Vector2(6f, 11f)), ("barn", new Vector2(9f, 7f)), ("market", new Vector2(9f, 7f)), ("net-shed", new Vector2(6f, 4.5f)), ("hall", new Vector2(12f, 9f)),
            ("workshop", new Vector2(7f, 5f)), ("keep", new Vector2(14f, 14f)), ("windmill", new Vector2(5.5f, 5.5f)),
        };

        private static readonly float[] Yaws = { 0f, 17f, 30f, 45f, 90f, 133f, 200f, 271f };

        /// <summary>The walkable cells reachable from <paramref name="from"/>, one cell to the next along the eight ways round.</summary>
        private static HashSet<(int, int)> Reach(HeightmapGround ground, Vector2 from)
        {
            var start = ((int)(from.x / Cell), (int)(from.y / Cell));
            var seen = new HashSet<(int, int)>();
            var queue = new Queue<(int, int)>();
            if (!Walkable(ground, start)) return seen;
            seen.Add(start);
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var (x, z) = queue.Dequeue();
                for (var dz = -1; dz <= 1; dz++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    var next = (x + dx, z + dz);
                    if (next.Item1 < 0 || next.Item2 < 0 || next.Item1 >= Cells || next.Item2 >= Cells || seen.Contains(next) || !Walkable(ground, next)) continue;
                    // A diagonal step only past two open cells: the way a body slides along the axes.
                    if (dx != 0 && dz != 0 && !Walkable(ground, (x + dx, z)) && !Walkable(ground, (x, z + dz))) continue;
                    seen.Add(next);
                    queue.Enqueue(next);
                }
            }
            return seen;
        }

        private static bool Walkable(HeightmapGround ground, (int x, int z) c) =>
            GroundExtensions.IsWalkable(ground.KindAt(new Vec3((c.x + 0.5f) * Cell, 0f, (c.z + 0.5f) * Cell)));

        private static (int, int) CellOf(Vector2 p) => ((int)(p.x / Cell), (int)(p.y / Cell));

        [Test]
        public void EveryBuildingHasADoorGapAndAFloorReachedOnlyThroughIt()
        {
            foreach (var (role, footprint) in Kinds())
            foreach (var yaw in Yaws)
            {
                var b = Building(role, footprint, yaw, Middle);
                var ground = Baked(b);
                var plan = Interiors.PlanFor(role, SettlementTrade.Auto, footprint, Interiors.IdOf(b));
                var outside = Interiors.ToWorld(b, new Vector2(0f, footprint.y / 2f + 2.2f)); // in front of the door
                var reach = Reach(ground, outside);
                var inside = Interiors.ToWorld(b, plan.Inside);
                Assert.That(reach, Has.Member(CellOf(inside)), $"{role} at {yaw}°: in through the door");
                Assert.That(ground.HeightAt(new Vec3(inside.x, 0f, inside.y)), Is.EqualTo(10f).Within(1e-3f), "a level floor");
                if (plan.HasCounter)
                {
                    Assert.That(reach, Has.Member(CellOf(Interiors.ToWorld(b, plan.Customer))), $"{role} at {yaw}°: the counter's front can be reached");
                    Assert.That(reach, Has.Member(CellOf(Interiors.ToWorld(b, plan.Keeper))), $"{role} at {yaw}°: the keeper gets behind the counter");
                }

                // The same building with its door bricked up (a door gap of nothing): the inside cannot be reached at all, so the walls are whole.
                var shut = Baked(b);
                foreach (var c in Enumerable.Range(0, Cells * Cells))
                {
                    var p = new Vector2((c % Cells + 0.5f) * Cell, (c / Cells + 0.5f) * Cell);
                    if (Interiors.CellAt(b, plan, p.x, p.y) == Interiors.Cell.Door) Block(shut, c % Cells, c / Cells);
                }
                Assert.That(Reach(shut, outside), Has.No.Member(CellOf(inside)), $"{role} at {yaw}°: no way in but the door");
            }
        }

        private static void Block(HeightmapGround ground, int x, int z)
        {
            var kinds = typeof(HeightmapGround).GetField("_kinds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            ((GroundKind[])kinds.GetValue(ground))[z * Cells + x] = GroundKind.Blocked;
        }

        [Test]
        public void AHunterWalksInThroughTheDoorAndNotThroughAWall()
        {
            var b = Building("house", new Vector2(6f, 5f), 0f, Middle);
            var ground = Baked(b);
            var config = new SimulationConfig { TickRate = 30, PlayerMoveSpeed = 4f, Ground = ground, Overworld = new OverworldDefinition(), Hub = new HubDefinition { Centre = new Vec3(5f, 0f, 5f) } };
            var world = new SimulationWorld(config);
            var front = Interiors.ToWorld(b, new Vector2(0f, 6f));
            world.AddPlayer(P, new Vec3(front.x, 10f, front.y));
            for (var i = 0; i < 30 * 3; i++) world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(0f, -1f) }); // straight in at the door
            var at = world.GetPlayer(P).Position;
            Assert.That(TownPlanner.Contains(new Vector2(b.position.x, b.position.z), 0f, b.footprint, at.X, at.Z, -0.5f), Is.True, "inside");

            var side = Interiors.ToWorld(b, new Vector2(6f, 0f));
            world.PlacePlayer(P, new Vec3(side.x, 10f, side.y));
            for (var i = 0; i < 30 * 3; i++) world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(-1f, 0f) }); // into the side wall
            at = world.GetPlayer(P).Position;
            Assert.That(at.X, Is.GreaterThan(b.position.x + b.footprint.x / 2f), "stopped by the wall, outside");
        }

        [Test]
        public void ABotFindsTheWayInFromBehind()
        {
            var b = Building("inn", new Vector2(9f, 7f), 30f, Middle);
            var ground = Baked(b);
            var plan = Interiors.PlanFor("inn", SettlementTrade.Auto, b.footprint, Interiors.IdOf(b));
            var behind = Interiors.ToWorld(b, new Vector2(0f, -7f));
            var goal = Interiors.ToWorld(b, plan.Customer);
            var at = new Vec3(behind.x, 10f, behind.y);
            var to = new Vec3(goal.x, 10f, goal.y);
            var trail = new System.Text.StringBuilder();
            for (var step = 0; step < 400 && (at - to).Length > 0.6f; step++)
            {
                var waypoint = GroundPath.NextWaypoint(ground, at, to);
                if (step % 10 == 0) trail.Append($"[{step}] at ({at.X:0.0},{at.Z:0.0}) -> ({waypoint.X:0.0},{waypoint.Z:0.0}); ");
                var offset = new Vec3(waypoint.X - at.X, 0f, waypoint.Z - at.Z);
                var length = offset.Length;
                if (length < 1e-4f) break;
                at = ground.Confine(at, at + offset * (System.Math.Min(0.25f, length) / length));
            }
            TestContext.WriteLine($"goal ({to.X:0.0},{to.Z:0.0}) {trail}");
            Assert.That((at - to).Length, Is.LessThan(0.8f), "round the building and in through its door: " + trail);
        }

        [Test]
        public void FurnitureIsLaidOutTheSameEveryTimeClearOfTheDoorway()
        {
            foreach (var (role, footprint) in Kinds())
            {
                var a = Interiors.PlanFor(role, SettlementTrade.Fishing, footprint, 1234);
                var b = Interiors.PlanFor(role, SettlementTrade.Fishing, footprint, 1234);
                Assert.That(b.Pieces.Select(p => (p.Kind, p.Local, p.Yaw)), Is.EqualTo(a.Pieces.Select(p => (p.Kind, p.Local, p.Yaw))), role);
                Assert.That(a.Pieces, Is.Not.Empty, $"{role} is furnished");
                var hz = footprint.y / 2f - Interiors.WallBand;
                foreach (var piece in a.Pieces)
                {
                    var rect = Interiors.RectOf(piece, 0f);
                    Assert.That(rect.Overlaps(new Rect(-Interiors.DoorHalfWidth, hz - 1f, 2f * Interiors.DoorHalfWidth, 1f)), Is.False, $"{role}: {piece.Kind} in the doorway");
                }
            }
            Assert.That(Interiors.PlanFor("house", SettlementTrade.Fishing, new Vector2(8f, 6f), 1).Pieces.Any(p => p.Kind == "nets"), Is.True, "a fishing town's houses keep nets");
            Assert.That(Interiors.PlanFor("house", SettlementTrade.Mining, new Vector2(8f, 6f), 1).Pieces.Any(p => p.Kind == "ore" || p.Kind == "picks"), Is.True, "a mining town's, ore and picks");
        }

        // --- Shops that sell ------------------------------------------------------------------------------

        private static readonly MaterialDefinition Iron = new MaterialDefinition { Id = "iron", Name = "Iron", SellValue = 10 };
        private static readonly GearDefinition Sword = new GearDefinition { Id = "iron-sword", Name = "Iron Sword", SellValue = 60, Slot = GearSlot.Weapon };

        private static ShopDefinition Smithy(string id, int buyPercent, Vec3 at)
        {
            var shop = new ShopDefinition { Id = id, Name = id, Position = at, Radius = 2.5f, SellPercent = 50, Business = true, BuyPercent = buyPercent, OpensHour = 7f, ClosesHour = 20f };
            shop.Wares.Add("iron");
            shop.Wares.Add("iron-sword");
            return shop;
        }

        private static SimulationWorld Market(int startHour = 10, int bag = 40)
        {
            var config = new SimulationConfig
            {
                TickRate = 30, StartHour = startHour, BagCapacity = bag, Materials = new[] { Iron }, Gear = new[] { Sword },
                Shops = new[] { Smithy("Testa/smithy", 150, new Vec3(0f, 0f, 0f)), Smithy("Altra/smithy", 110, new Vec3(50f, 0f, 0f)) },
            };
            var world = new SimulationWorld(config);
            world.AddPlayer(P, Vec3.Zero);
            return world;
        }

        private static void Do(SimulationWorld world, PlayerAction action) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(0f, 0f, action: action) });

        [Test]
        public void EachShopSellsAtItsOwnPrice()
        {
            var world = Market();
            world.SetGoldForTesting(P, 1000);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            Do(world, PlayerAction.BuyWare("iron"));
            Assert.That(world.MaterialCount(P, "iron"), Is.EqualTo(1));
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(1000 - 15), "150% of 10");
            world.PlacePlayer(P, new Vec3(50f, 0f, 0f));
            Do(world, PlayerAction.BuyWare("iron"));
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(1000 - 15 - 11), "the other smithy charges 110%");
            Do(world, PlayerAction.BuyWare("iron-sword"));
            Assert.That(world.HasGear(P, "iron-sword"), Is.True, "gear goes in the bag");
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(1000 - 15 - 11 - 66));
        }

        [Test]
        public void AShopRefusesWithTooLittleGoldAFullBagOrAtNight()
        {
            var world = Market(bag: 0);
            world.SetGoldForTesting(P, 12);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            Do(world, PlayerAction.BuyWare("iron-sword"));
            Assert.That(world.Events.OfType<PurchaseRefused>().Single().Reason, Is.EqualTo(PurchaseRefusal.NotEnoughGold));
            world.SetGoldForTesting(P, 112);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            Do(world, PlayerAction.BuyWare("iron-sword"));
            Assert.That(world.Events.OfType<PurchaseRefused>().Single().Reason, Is.EqualTo(PurchaseRefusal.BagFull), "no room in the bag");
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(112), "nothing taken");

            var night = Market(startHour: 23);
            night.SetGoldForTesting(P, 100);
            night.Step(new Dictionary<PlayerId, PlayerCommand>());
            Assert.That(night.ShopIsOpen(night.Shops[0]), Is.False);
            Do(night, PlayerAction.BuyWare("iron"));
            Assert.That(night.Events.OfType<PurchaseRefused>().Single().Reason, Is.EqualTo(PurchaseRefusal.Shut));
            Assert.That(night.MaterialCount(P, "iron"), Is.Zero, "a shut shop sells nothing");
        }

        [Test]
        public void ABusinessStandsAtItsBuildingsCounterWithAKeeper()
        {
            var asset = ScriptableObject.CreateInstance<OverworldAsset>();
            try
            {
                var b = Building("smithy", new Vector2(7f, 6f), 30f, new Vector2(100f, 100f));
                var settlement = new OverworldAsset.SettlementData { label = "Testa", centre = new Vector3(100f, 10f, 100f), radius = 40f, style = TownStyle.Village, trade = SettlementTrade.Mining };
                asset.Set(Vector2.zero, 250f, 1, 1, "x", null, null, false, Vector3.zero, 0f, null, null, 4f, 1f, 4f,
                    new List<OverworldAsset.BuildingData> { b }, null, null, new List<OverworldAsset.SettlementData> { settlement });
                var placed = asset.PlaceBusinesses(new[] { Smithy("Testa/smithy", 150, Vec3.Zero), Smithy("Nowhere/smithy", 150, Vec3.Zero) });
                Assert.That(placed.Select(s => s.Id), Is.EquivalentTo(new[] { "Testa/smithy" }), "a business with no building in this world is left out");
                var customer = OverworldAsset.CustomerSpot(b);
                Assert.That(new Vector2(placed[0].Position.X, placed[0].Position.Z), Is.EqualTo(customer).Using<Vector2>((x, y) => (x - y).sqrMagnitude < 1e-4f ? 0 : 1));
                var town = TownLayouts.Build(asset).Single();
                var counter = town.Spots.Single(s => s.Kind == TownSpotKind.Counter);
                Assert.That(counter.Work, Is.EqualTo("Testa/smithy"), "the keeper's post names the shop");
            }
            finally { Object.DestroyImmediate(asset); }
        }
    }
}
