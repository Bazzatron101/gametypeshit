using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 127: crafting materials stack in the bag, sell at stores, and are saved.</summary>
    public class MaterialTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 ShopAt = new Vec3(5f, 0f, 5f);

        private static SimulationConfig Config() => new SimulationConfig
        {
            TickRate = 60,
            Materials = new[]
            {
                new MaterialDefinition { Id = "wood", Name = "Wood", Tier = "E", SellValue = 10 },
                new MaterialDefinition { Id = "iron", Name = "Iron Ore", Tier = "E", SellValue = 20 },
            },
            Shops = new[] { new ShopDefinition { Id = "guild", Name = "Guild", Position = ShopAt, Radius = 3f, SellPercent = 50 } },
        };

        private static SimulationWorld World(Vec3? at = null)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, at ?? ShopAt);
            return world;
        }

        private static void Step(SimulationWorld world, PlayerCommand? command = null, int ticks = 1)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = command ?? PlayerCommand.None });
        }

        private static PlayerCommand Sell(string id) => new PlayerCommand(0f, 0f, action: PlayerAction.Sell(id));

        [Test]
        public void MaterialsStackWithCounts()
        {
            var world = World();
            world.GrantMaterial(P, "wood", 3);
            world.GrantMaterial(P, "wood", 2);
            world.GrantMaterial(P, "iron", 1);
            Step(world);

            Assert.That(world.MaterialCount(P, "wood"), Is.EqualTo(5));
            Assert.That(world.GetPlayer(P).Materials, Is.EqualTo(new Dictionary<string, int> { ["wood"] = 5, ["iron"] = 1 }));
        }

        [Test]
        public void AnUnknownMaterialIsRefused()
        {
            Assert.Throws<System.ArgumentException>(() => World().GrantMaterial(P, "unobtainium", 1));
        }

        [Test]
        public void SellingOneAndSellingAllPayTheStoresShare()
        {
            var world = World();
            world.GrantMaterial(P, "wood", 4);
            Step(world);

            Step(world, Sell("wood"));
            Assert.That((world.MaterialCount(P, "wood"), world.GetPlayer(P).Gold), Is.EqualTo((3, 5)), "half of 10");

            Step(world, new PlayerCommand(0f, 0f, action: PlayerAction.SellAll("wood")));
            Assert.That((world.MaterialCount(P, "wood"), world.GetPlayer(P).Gold), Is.EqualTo((0, 20)));
            Assert.That(world.GetPlayer(P).Materials.ContainsKey("wood"), Is.False);
        }

        [Test]
        public void NothingSellsAwayFromAStore()
        {
            var world = World(new Vec3(50f, 0f, 50f));
            world.GrantMaterial(P, "wood", 2);
            Step(world);
            Step(world, Sell("wood"));
            Assert.That(world.MaterialCount(P, "wood"), Is.EqualTo(2));
        }

        [Test]
        public void MaterialsAreSavedWithTheCharacter()
        {
            var world = World();
            world.GrantMaterial(P, "iron", 7);
            Step(world);

            var record = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            Assert.That(record.Materials, Is.EqualTo(new Dictionary<string, int> { ["iron"] = 7 }));

            var next = new SimulationWorld(Config());
            next.AddPlayer(P, ShopAt, record);
            Assert.That(next.MaterialCount(P, "iron"), Is.EqualTo(7));
        }

        [Test]
        public void AVersion8SaveLoadsWithNoMaterials()
        {
            var old = CharacterCodec.Decode(CharacterCodec.EncodeVersion8ForTests(new CharacterRecord { Level = 3 }));
            Assert.That(old.Materials, Is.Empty);
        }

        [Test]
        public void AGuestSeesTheirMaterialsInASnapshot()
        {
            var world = World();
            world.GrantMaterial(P, "wood", 9);
            Step(world);

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            Assert.That(guest.MaterialCount(P, "wood"), Is.EqualTo(9));
        }
    }
}
