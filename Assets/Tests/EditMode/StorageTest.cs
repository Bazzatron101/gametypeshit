using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 144: the town chest keeps gear and stacks of materials per character.</summary>
    public class StorageTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 Chest = new Vec3(5f, 0f, 5f);
        private static readonly GearDefinition Hood = new GearDefinition { Id = "hood", Name = "Hood", Slot = GearSlot.Head, SellValue = 10 };

        private static SimulationConfig Config() => new SimulationConfig
        {
            TickRate = 60,
            Gear = new[] { Hood },
            Materials = new[] { new MaterialDefinition { Id = "wood", Name = "Wood", Tier = "E", SellValue = 5 } },
            Storages = new[] { new StorageDefinition { Id = "chest", Name = "Chest", Position = Chest, Radius = 3f } },
        };

        private static SimulationWorld World(Vec3? at = null)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, at ?? Chest);
            world.GiveGear(P, "hood");
            world.GrantMaterial(P, "wood", 5);
            Step(world);
            return world;
        }

        private static void Step(SimulationWorld world, PlayerAction action = default)
        {
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = action.IsNone ? PlayerCommand.None : new PlayerCommand(0f, 0f, action: action) });
        }

        [Test]
        public void GearAndStacksMoveToTheChestAndBack()
        {
            var world = World();

            Step(world, PlayerAction.Store("hood"));
            Step(world, PlayerAction.Store("wood"));
            Step(world, PlayerAction.StoreAll("wood"));
            var stored = world.GetPlayer(P);
            Assert.That(stored.Bag, Is.Empty);
            Assert.That(stored.StoredGear.Select(g => g.Id), Is.EqualTo(new[] { "hood" }));
            Assert.That(stored.StoredMaterials["wood"], Is.EqualTo(5));
            Assert.That(stored.Materials, Is.Empty);

            Step(world, PlayerAction.Take("wood"));
            Step(world, PlayerAction.Take("hood"));
            var back = world.GetPlayer(P);
            Assert.That(back.Bag.Select(g => g.Id), Is.EqualTo(new[] { "hood" }));
            Assert.That((back.Materials["wood"], back.StoredMaterials["wood"]), Is.EqualTo((1, 4)));

            Step(world, PlayerAction.TakeAll("wood"));
            Assert.That(world.GetPlayer(P).Materials["wood"], Is.EqualTo(5));
        }

        [Test]
        public void AWornPieceStaysOnUntilItIsTakenOff()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, Chest);
            world.GiveGear(P, "hood", equip: true);
            Step(world);

            Step(world, PlayerAction.Store("hood"));

            Assert.That(world.GetPlayer(P).StoredGear, Is.Empty);
        }

        [Test]
        public void NothingMovesAwayFromTheChest()
        {
            var world = World(new Vec3(50f, 0f, 50f));
            Step(world, PlayerAction.Store("hood"));
            Step(world, PlayerAction.StoreAll("wood"));
            Assert.That(world.GetPlayer(P).StoredGear, Is.Empty);
            Assert.That(world.GetPlayer(P).Materials["wood"], Is.EqualTo(5));
        }

        [Test]
        public void TheChestIsSavedWithTheCharacter()
        {
            var world = World();
            Step(world, PlayerAction.Store("hood"));
            Step(world, PlayerAction.StoreAll("wood"));

            var record = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            var next = new SimulationWorld(Config());
            next.AddPlayer(P, Chest, record);

            Assert.That(next.GetPlayer(P).StoredGear.Select(g => g.Id), Is.EqualTo(new[] { "hood" }));
            Assert.That(next.GetPlayer(P).StoredMaterials["wood"], Is.EqualTo(5));
        }

        [Test]
        public void AnOlderSaveLoadsWithAnEmptyChestAndASnapshotCarriesIt()
        {
            var old = CharacterCodec.Decode(CharacterCodec.EncodeVersion9ForTests(new CharacterRecord { Level = 2 }));
            Assert.That(old.StoredGear, Is.Empty);

            var world = World();
            Step(world, PlayerAction.Store("hood"));
            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(guest.GetPlayer(P).StoredGear.Select(g => g.Id), Is.EqualTo(new[] { "hood" }));
        }
    }
}
