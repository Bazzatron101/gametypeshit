using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 119: food and camping gear, the party's shared rations, wear and repair.</summary>
    public class CampSuppliesTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);
        private static readonly Vec3 ShopAt = new Vec3(5f, 0f, 5f);

        private static SimulationConfig Config()
        {
            var shop = new ShopDefinition { Id = "outfitter", Name = "Outfitter", Position = ShopAt, Radius = 3f, SellPercent = 50, Repairs = true };
            shop.Stock.AddRange(new[] { "plain", "hearty", "worn", "fine" });
            return new SimulationConfig
            {
                TickRate = 10,
                Foods = new[] { new FoodDefinition { Id = "plain", Name = "Plain", Rations = 1, Price = 10 }, new FoodDefinition { Id = "hearty", Name = "Hearty", Rations = 2, Price = 25 } },
                CampingGear = new[]
                {
                    new CampingGearDefinition { Id = "worn", Name = "Worn", WearPerCamp = 20, RepairCostPerPoint = 1, Price = 60 },
                    new CampingGearDefinition { Id = "fine", Name = "Fine", WearPerCamp = 5, RepairCostPerPoint = 4, Price = 600 },
                },
                Shops = new[] { shop },
            };
        }

        private static SimulationWorld World(params PlayerId[] players)
        {
            var world = new SimulationWorld(Config());
            foreach (var id in players) world.AddPlayer(id, ShopAt);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        private static void Say(SimulationWorld world, PlayerId who, PlayerAction action) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [who] = new PlayerCommand(0f, 0f, action: action) });

        [Test]
        public void BuyingFoodAndKitsSpendsGoldAndStacksFood()
        {
            var world = World(A);
            world.SetGoldForTesting(A, 150);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            Say(world, A, PlayerAction.Buy("plain"));
            Say(world, A, PlayerAction.Buy("plain"));
            Say(world, A, PlayerAction.Buy("hearty"));
            Say(world, A, PlayerAction.Buy("worn"));
            Say(world, A, PlayerAction.Buy("fine")); // 600: too dear

            var me = world.GetPlayer(A);
            Assert.That((me.Food["plain"], me.Food["hearty"]), Is.EqualTo((2, 1)));
            Assert.That(me.CampKits.Select(k => (k.Id, k.Condition)), Is.EqualTo(new[] { ("worn", 100) }));
            Assert.That(me.Gold, Is.EqualTo(150 - 20 - 25 - 60), "the fine kit was refused");
        }

        [Test]
        public void ThePartysRationsCountEveryonesFoodAndTakingSpendsIt()
        {
            var world = World(A, B);
            world.GrantFood(A, "plain", 2);
            world.GrantFood(B, "hearty", 2);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            Assert.That(world.PartyRations(), Is.EqualTo(2 + 4));
            Assert.That(world.TakeRations(100), Is.False);
            Assert.That(world.PartyRations(), Is.EqualTo(6), "too little: nothing taken");

            Assert.That(world.TakeRations(3), Is.True);
            Assert.That(world.PartyRations(), Is.LessThanOrEqualTo(3));
        }

        [Test]
        public void TheBestConditionKitInThePartyIsTheOneThatWears()
        {
            var world = World(A, B);
            world.GrantCampingKit(A, "worn", 50);
            world.GrantCampingKit(B, "fine", 90);
            world.GrantCampingKit(B, "worn", 100);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            var best = world.BestCampKit().Value;
            Assert.That((best.owner, best.kit.Id, best.kit.Condition), Is.EqualTo((B, "worn", 100)));

            Assert.That(world.WearBestCampKit(), Is.EqualTo(100));
            var after = world.GetPlayer(B).CampKits.Select(k => (k.Id, k.Condition)).ToArray();
            Assert.That(after, Is.EqualTo(new[] { ("fine", 90), ("worn", 80) }), "only that piece wears, by its own wear");
            Assert.That(world.GetPlayer(A).CampKits.Single().Condition, Is.EqualTo(50));
        }

        [Test]
        public void RepairingCostsGoldPerPointAndOnlyAtATrader()
        {
            var world = World(A);
            world.GrantCampingKit(A, "fine", 90);
            world.SetGoldForTesting(A, 100);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            Assert.That(world.RepairCost(A, 0), Is.EqualTo(40), "10 points at 4");

            Say(world, A, PlayerAction.Repair(0));

            Assert.That(world.GetPlayer(A).CampKits.Single().Condition, Is.EqualTo(100));
            Assert.That(world.GetPlayer(A).Gold, Is.EqualTo(60));

            var far = new SimulationWorld(Config());
            far.AddPlayer(A, new Vec3(80f, 0f, 80f));
            far.GrantCampingKit(A, "fine", 50);
            far.SetGoldForTesting(A, 500);
            far.Step(new Dictionary<PlayerId, PlayerCommand>());
            Say(far, A, PlayerAction.Repair(0));
            Assert.That(far.GetPlayer(A).CampKits.Single().Condition, Is.EqualTo(50), "no trader here");
        }

        [Test]
        public void FoodAndConditionsAreSavedAndSeenByGuests()
        {
            var world = World(A);
            world.GrantFood(A, "hearty", 3);
            world.GrantCampingKit(A, "worn", 35);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            var record = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(A)));
            var next = new SimulationWorld(Config());
            next.AddPlayer(A, ShopAt, record);
            Assert.That(next.FoodCount(A, "hearty"), Is.EqualTo(3));
            Assert.That(next.GetPlayer(A).CampKits.Single().Condition, Is.EqualTo(35));

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(guest.GetPlayer(A).CampKits.Single().Condition, Is.EqualTo(35));
            Assert.That(CharacterCodec.Decode(CharacterCodec.EncodeVersion12ForTests(new CharacterRecord())).Food, Is.Empty);
        }
    }
}
