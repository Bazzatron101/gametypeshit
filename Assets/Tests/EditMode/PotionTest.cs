using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 142: mana potions are bought, kept, and drunk with a cooldown.</summary>
    public class PotionTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 ShopAt = new Vec3(5f, 0f, 5f);

        private static SimulationConfig Config()
        {
            var shop = new ShopDefinition { Id = "market", Name = "Market", Position = ShopAt, Radius = 3f, SellPercent = 50 };
            shop.Stock.Add("mana-potion");
            return new SimulationConfig
            {
                TickRate = 10, PlayerMaxMana = 100, PotionCooldownSeconds = 20f,
                Potions = new[] { new PotionDefinition { Id = "mana-potion", Name = "Mana Potion", ManaPercent = 25, Price = 40 } },
                Shops = new[] { shop },
            };
        }

        private static SimulationWorld World()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, ShopAt);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        private static void Say(SimulationWorld world, PlayerAction action) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(0f, 0f, action: action) });

        private static void SpendMana(SimulationWorld world, int amount)
        {
            world.SetManaForTesting(P, world.GetPlayer(P).MaxMana - amount);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
        }

        [Test]
        public void ADrinkRestoresAQuarterOfMaxManaAndNeverMore()
        {
            var world = World();
            world.GrantPotion(P, "mana-potion", 2);
            SpendMana(world, 60); // 40 of 100
            Say(world, PlayerAction.Drink());
            Assert.That(world.GetPlayer(P).Mana, Is.EqualTo(65));
            Assert.That(world.PotionCount(P, "mana-potion"), Is.EqualTo(1));

            world.GrantPotion(P, "mana-potion", 1);
            SpendMana(world, 10);
            for (var i = 0; i < 205; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>()); // past the 20 s cooldown
            Say(world, PlayerAction.Drink());
            Assert.That(world.GetPlayer(P).Mana, Is.EqualTo(100), "capped at the maximum");
        }

        [Test]
        public void TheCooldownBlocksASecondDrinkAndNoPotionMeansNothing()
        {
            var world = World();
            Say(world, PlayerAction.Drink());
            Assert.That(world.GetPlayer(P).Potions, Is.Empty, "refused with none");

            world.GrantPotion(P, "mana-potion", 2);
            SpendMana(world, 90);
            Say(world, PlayerAction.Drink());
            var after = world.GetPlayer(P).Mana;
            Say(world, PlayerAction.Drink());
            Assert.That(world.GetPlayer(P).Mana, Is.EqualTo(after), "the second is blocked");
            Assert.That(world.PotionCount(P, "mana-potion"), Is.EqualTo(1));
            Assert.That(world.GetPlayer(P).PotionCooldownTicks, Is.GreaterThan(0));
        }

        [Test]
        public void BuyingNeedsTheGoldAndAStoreThatSellsIt()
        {
            var world = World();
            world.SetGoldForTesting(P, 100);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            Say(world, PlayerAction.Buy("mana-potion"));
            Say(world, PlayerAction.Buy("mana-potion"));
            Say(world, PlayerAction.Buy("mana-potion"));

            Assert.That(world.PotionCount(P, "mana-potion"), Is.EqualTo(2), "100 gold buys two at 40");
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(20));
        }

        [Test]
        public void PotionsAreSavedAndGuestsSeeTheCooldown()
        {
            var world = World();
            world.GrantPotion(P, "mana-potion", 3);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            Say(world, PlayerAction.Drink());

            var record = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            Assert.That(record.Potions["mana-potion"], Is.EqualTo(2));
            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(guest.GetPlayer(P).PotionCooldownTicks, Is.EqualTo(world.GetPlayer(P).PotionCooldownTicks));
            Assert.That(CharacterCodec.Decode(CharacterCodec.EncodeVersion11ForTests(new CharacterRecord())).Potions, Is.Empty);
        }
    }
}
