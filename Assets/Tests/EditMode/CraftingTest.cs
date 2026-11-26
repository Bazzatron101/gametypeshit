using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Crafting at the smith (ticket 130): materials and a fee for a copy at a rolled rarity; odds by experience, Luck and forge score.</summary>
    public class CraftingTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 HubCentre = new Vec3(0f, 0f, -60f);
        private static readonly Vec3 SmithAt = HubCentre + new Vec3(6f, 0f, 0f);

        private static GearDefinition Blade() => new GearDefinition { Id = "blade", Name = "Blade", Slot = GearSlot.Weapon, Rarity = Rarity.Rare, Tags = Array.Empty<string>(), SellValue = 120 };

        private static SimulationConfig Config(int[] baseWeights = null)
        {
            var recipe = new GearRecipeDefinition { Id = "blade-recipe", OutputGearId = "blade", Fee = 100 };
            recipe.Materials.Add(new RecipeIngredient { MaterialId = "iron", Count = 3 });
            recipe.Materials.Add(new RecipeIngredient { MaterialId = "wood", Count = 1 });
            var found = new GearRecipeDefinition { Id = "secret", OutputGearId = "blade", Fee = 0, FoundOnly = true };
            found.Materials.Add(new RecipeIngredient { MaterialId = "iron", Count = 1 });
            var smith = new SmithDefinition { Id = "smith", Name = "Smith", Position = SmithAt, Radius = 2f };
            smith.RecipeIds.Add("blade-recipe");
            var odds = new RarityOddsDefinition();
            if (baseWeights != null) odds.BaseWeights = baseWeights;
            return new SimulationConfig
            {
                TickRate = 60,
                Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
                Hub = new HubDefinition { Centre = HubCentre, Width = 30f, Length = 20f },
                Gear = new[] { Blade() },
                RarityOdds = odds,
                Materials = new[] { new MaterialDefinition { Id = "iron", Name = "Iron", Tier = "E", SellValue = 1 }, new MaterialDefinition { Id = "wood", Name = "Wood", Tier = "E", SellValue = 1 } },
                GearRecipes = new[] { recipe, found },
                Smiths = new[] { smith },
            };
        }

        private static SimulationWorld World(SimulationConfig config = null, Vec3? at = null, int iron = 12, int wood = 4, int gold = 1000, CharacterRecord record = null)
        {
            var world = new SimulationWorld(config ?? Config());
            if (record != null) world.AddPlayer(P, at ?? SmithAt, record); else world.AddPlayer(P, at ?? SmithAt);
            world.GrantMaterial(P, "iron", iron);
            world.GrantMaterial(P, "wood", wood);
            world.SetGoldForTesting(P, gold);
            Step(world);
            return world;
        }

        private static List<SimulationEvent> Step(SimulationWorld world, PlayerAction action = default)
        {
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = action.IsNone ? PlayerCommand.None : new PlayerCommand(0f, 0f, action: action) });
            return world.Events.ToList();
        }

        [Test]
        public void CraftingUsesTheMaterialsAndFeeAndGivesACopy()
        {
            var world = World();

            var events = Step(world, PlayerAction.Craft("blade-recipe", 50));

            var crafted = events.OfType<ItemCrafted>().Single();
            Assert.That(crafted.IsRuined, Is.False);
            var state = world.GetPlayer(P);
            Assert.That(state.Materials["iron"], Is.EqualTo(9));
            Assert.That(state.Materials["wood"], Is.EqualTo(3));
            Assert.That(state.Gold, Is.EqualTo(900));
            Assert.That(state.Bag.Select(g => g.BaseId), Is.EqualTo(new[] { "blade" }));
            Assert.That(state.Bag[0].Id, Is.EqualTo(crafted.GearId));
            Assert.That(state.CraftCount, Is.EqualTo(1));
        }

        [Test]
        public void AnUnknownRecipeAMissingMaterialTooLittleGoldOrNoSmithIsRefused()
        {
            Step(World(), PlayerAction.Craft("nothing", 50));

            var noWood = World(wood: 0);
            Assert.That(Step(noWood, PlayerAction.Craft("blade-recipe", 50)).OfType<ItemCrafted>(), Is.Empty);

            var poor = World(gold: 99);
            Assert.That(Step(poor, PlayerAction.Craft("blade-recipe", 50)).OfType<ItemCrafted>(), Is.Empty);

            var away = World(at: HubCentre + new Vec3(-8f, 0f, 0f));
            Assert.That(Step(away, PlayerAction.Craft("blade-recipe", 50)).OfType<ItemCrafted>(), Is.Empty);

            var notTaught = World();
            Assert.That(Step(notTaught, PlayerAction.Craft("secret", 50)).OfType<ItemCrafted>(), Is.Empty, "a found-only recipe the hunter has not found");
        }

        [Test]
        public void AFoundRecipeWorksAtAnySmith()
        {
            var record = new CharacterRecord { Level = 1 };
            record.KnownGearRecipes.Add("secret");
            var world = World(record: record);

            Assert.That(world.RecipesAt(P, world.SmithInReach(P)).Select(r => r.Id), Is.EquivalentTo(new[] { "blade-recipe", "secret" }));
            Assert.That(Step(world, PlayerAction.Craft("secret", 50)).OfType<ItemCrafted>().Single().IsRuined, Is.False);
            Assert.That(CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P))).KnownGearRecipes, Is.EqualTo(new[] { "secret" }));
        }

        [Test]
        public void TheOddsMoveFromTheDropOddsToTheCraftedOddsOverAHundredCrafts()
        {
            var config = Config();
            var fresh = new SimulationWorld(config);
            fresh.AddPlayer(P, SmithAt);
            Assert.That(fresh.CraftOdds(P, 50), Is.EqualTo(new[] { 6000, 2800, 1000, 200 }), "60/28/10/2 to start");

            int[] After(int crafts)
            {
                var record = new CharacterRecord { Level = 1, CraftCount = crafts };
                var world = new SimulationWorld(config);
                world.AddPlayer(P, SmithAt, record);
                return world.CraftOdds(P, 50);
            }
            Assert.That(After(50), Is.EqualTo(new[] { 4250, 2900, 1750, 1100 }), "half way between the two");
            Assert.That(After(100), Is.EqualTo(new[] { 2500, 3000, 2500, 2000 }), "25/30/25/20");
            Assert.That(After(500), Is.EqualTo(new[] { 2500, 3000, 2500, 2000 }), "and no further");
        }

        [Test]
        public void LuckTipsTheOddsTowardTheRarerTiers()
        {
            var config = Config();
            var plain = new SimulationWorld(config);
            plain.AddPlayer(P, SmithAt);
            var lucky = new SimulationWorld(config);
            lucky.AddPlayer(P, SmithAt, new CharacterRecord { Level = 1, Stats = new[] { 10, 10, 10, 10, 10, 40 } });

            var a = plain.CraftOdds(P, 50);
            var b = lucky.CraftOdds(P, 50);

            Assert.That(b[3], Is.GreaterThan(a[3]));
            Assert.That(b[2], Is.GreaterThan(a[2]));
            Assert.That(b[0], Is.LessThan(a[0]));
            Assert.That(b.Sum(), Is.EqualTo(SimulationWorld.OddsScale));
        }

        [Test]
        public void AScoreOfOneHundredDoublesEpicAndLegendaryAndAScoreOfThirtyHalvesThem()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, SmithAt, new CharacterRecord { Level = 1, CraftCount = 100 });

            Assert.That(world.CraftOdds(P, 50), Is.EqualTo(new[] { 2500, 3000, 2500, 2000 }));
            Assert.That(world.CraftOdds(P, 100), Is.EqualTo(new[] { 0, 1000, 5000, 4000 }), "x2: the change comes out of Common, then Rare");
            Assert.That(world.CraftOdds(P, 75), Is.EqualTo(new[] { 250, 3000, 3750, 3000 }), "x1.5 half way up the line");
            Assert.That(world.CraftOdds(P, 30), Is.EqualTo(new[] { 4750, 3000, 1250, 1000 }), "x0.5: the change goes back to Common");
            Assert.That(world.CraftOdds(P, 20), Is.EqualTo(new[] { 0, 0, 0, 0 }), "ruined: no odds");
            foreach (var score in new[] { 25, 49, 50, 51, 80, 99, 100 }) Assert.That(world.CraftOdds(P, score).Sum(), Is.EqualTo(SimulationWorld.OddsScale), $"score {score} adds up");
        }

        [Test]
        public void ATerribleScoreRuinsThePieceAndReturnsHalfTheMaterialsAndTheFee()
        {
            var world = World();

            var events = Step(world, PlayerAction.Craft("blade-recipe", 20));

            Assert.That(events.OfType<ItemCrafted>().Single().IsRuined, Is.True);
            var state = world.GetPlayer(P);
            Assert.That(state.Bag, Is.Empty);
            Assert.That(state.Materials["iron"], Is.EqualTo(12 - 2), "half of 3, rounded up, is lost");
            Assert.That(state.Materials["wood"], Is.EqualTo(3), "half of 1, rounded up, is the one");
            Assert.That(state.Gold, Is.EqualTo(1000), "the fee comes back (it is never taken)");
            Assert.That(state.CraftCount, Is.EqualTo(1), "a ruined craft still counts");
        }

        [Test]
        public void ACraftedLegendaryKeepsItsRarityThroughSaveAndLoadAndASnapshot()
        {
            var config = Config(new[] { 1, 1, 1, 1000000 }); // a craft is all but certain to be Legendary
            var world = World(config);
            var gear = Step(world, PlayerAction.Craft("blade-recipe", 50)).OfType<ItemCrafted>().Single().GearId;
            Assert.That(gear, Is.EqualTo("blade#Legendary"));

            var saved = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            Assert.That(saved.Gear, Is.EqualTo(new[] { "blade#Legendary" }));
            var again = new SimulationWorld(config);
            again.AddPlayer(P, SmithAt, saved);
            Assert.That(again.GetPlayer(P).Bag.Single().Rarity, Is.EqualTo(Rarity.Legendary));
            Assert.That(again.GetPlayer(P).CraftCount, Is.EqualTo(1));

            var copy = SimulationWorld.FromSnapshot(config, world.CaptureSnapshot());
            Assert.That(copy.GetPlayer(P).Bag.Single().Rarity, Is.EqualTo(Rarity.Legendary));
        }

        [Test]
        public void ASecondCopyOfTheSameKindIsADuplicateToSell()
        {
            var config = Config(new[] { 1, 1, 1, 1000000 });
            var world = World(config);
            Step(world, PlayerAction.Craft("blade-recipe", 50));
            Step(world, PlayerAction.Craft("blade-recipe", 50));

            var state = world.GetPlayer(P);
            Assert.That(state.Bag.Count, Is.EqualTo(1));
            Assert.That(state.Duplicates.Select(d => d.Id), Is.EqualTo(new[] { "blade#Legendary" }));
        }

        [Test]
        public void TheRollIsTheSameOnEveryMachine()
        {
            string Run()
            {
                var world = World();
                var ids = new List<string>();
                for (var i = 0; i < 6; i++)
                {
                    world.GrantMaterial(P, "iron", 3);
                    world.GrantMaterial(P, "wood", 1);
                    ids.AddRange(Step(world, PlayerAction.Craft("blade-recipe", 80)).OfType<ItemCrafted>().Select(c => c.GearId));
                }
                return string.Join(",", ids);
            }
            Assert.That(Run(), Is.EqualTo(Run()));
        }

        // --- Paying the smith (ticket 131) ---------------------------------------------------------

        [TestCase(Rarity.Common, 500)]
        [TestCase(Rarity.Rare, 2500)]
        [TestCase(Rarity.Epic, 12500)]
        public void PayingTheSmithMakesThePieceAtExactlyTheChosenRarityForTheScaledPrice(Rarity rarity, int price)
        {
            var world = World(gold: 20000);
            Assert.That(world.SmithPrice(world.GearRecipeById("blade-recipe"), rarity), Is.EqualTo(price), "fee 100 x 5 for Common, x5 for Rare, x25 for Epic");

            var events = Step(world, PlayerAction.Smith("blade-recipe", rarity));

            var made = events.OfType<ItemCrafted>().Single();
            Assert.That(world.GearById(made.GearId).Rarity, Is.EqualTo(rarity));
            var state = world.GetPlayer(P);
            Assert.That(state.Gold, Is.EqualTo(20000 - price));
            Assert.That(state.Materials["iron"], Is.EqualTo(9), "the materials too");
            Assert.That(state.CraftCount, Is.EqualTo(0), "the smith's work is not the hunter's experience");
        }

        [Test]
        public void TheSmithNeverMakesLegendaryAndRefusesWhenShort()
        {
            var world = World(gold: 1000000);
            Assert.That(world.SmithPrice(world.GearRecipeById("blade-recipe"), Rarity.Legendary), Is.Negative);
            Assert.That(Step(world, PlayerAction.Smith("blade-recipe", Rarity.Legendary)).OfType<ItemCrafted>(), Is.Empty);
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(1000000));

            var poor = World(gold: 499);
            Assert.That(Step(poor, PlayerAction.Smith("blade-recipe", Rarity.Common)).OfType<ItemCrafted>(), Is.Empty, "one gold short");
            var noWood = World(gold: 20000, wood: 0);
            Assert.That(Step(noWood, PlayerAction.Smith("blade-recipe", Rarity.Common)).OfType<ItemCrafted>(), Is.Empty, "and the materials are needed too");
            var away = World(at: HubCentre + new Vec3(-8f, 0f, 0f), gold: 20000);
            Assert.That(Step(away, PlayerAction.Smith("blade-recipe", Rarity.Common)).OfType<ItemCrafted>(), Is.Empty);
            Assert.That(Step(World(gold: 20000), new PlayerAction(ActionKind.Smith, "blade-recipe", number: 99) /* no such rarity (was "Mythic") */).OfType<ItemCrafted>(), Is.Empty);
        }

        [Test]
        public void ThePricesFollowTheConfiguredMultipliers()
        {
            var config = Config();
            config.RarityOdds.SmithFeeMultiplier = 2;
            config.RarityOdds.SmithRareMultiplier = 3;
            config.RarityOdds.SmithEpicMultiplier = 10;
            var world = new SimulationWorld(config);
            var recipe = world.GearRecipeById("blade-recipe");

            Assert.That(new[] { Rarity.Common, Rarity.Rare, Rarity.Epic }.Select(r => world.SmithPrice(recipe, r)), Is.EqualTo(new[] { 200, 600, 2000 }));
        }

        [Test]
        public void ABadRecipeIsRefused()
        {
            var config = Config();
            config.GearRecipes[0].Materials.Add(new RecipeIngredient { MaterialId = "nothing", Count = 1 });
            Assert.Throws<ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
