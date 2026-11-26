using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Cooking in town (ticket 134): recipes, ingredients, meals that remember their buff, and cooking experience.</summary>
    public class CookingTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 HubCentre = new Vec3(0f, 0f, -60f);
        private static readonly Vec3 KitchenAt = HubCentre + new Vec3(-6f, 0f, 0f);

        private static MaterialDefinition Ingredient(string id) => new MaterialDefinition { Id = id, Name = id, Tier = "E", SellValue = 2, IsIngredient = true };

        private static SimulationConfig Config()
        {
            var recipes = new List<MealRecipeDefinition>();
            var plain = new MealRecipeDefinition { Id = "stew", Name = "Stew", Servings = 2, KnownFromStart = true };
            plain.Ingredients.Add(new RecipeIngredient { MaterialId = "meat", Count = 1 });
            plain.Ingredients.Add(new RecipeIngredient { MaterialId = "salt", Count = 1 });
            plain.Buff.Add(new StatBonus(Stat.Strength, 2));
            var fancy = new MealRecipeDefinition { Id = "roast", Name = "Roast", Servings = 3, Price = 100 };
            fancy.Ingredients.Add(new RecipeIngredient { MaterialId = "meat", Count = 2 });
            fancy.Buff.Add(new StatBonus(Stat.Vitality, 3));
            fancy.Buff.Add(new StatBonus(Stat.Luck, 3));
            recipes.Add(plain);
            recipes.Add(fancy);
            var kitchen = new KitchenDefinition { Id = "inn", Name = "Inn", Position = KitchenAt, Radius = 2f };
            kitchen.RecipesForSale.Add("roast");
            return new SimulationConfig
            {
                TickRate = 60,
                Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
                Hub = new HubDefinition { Centre = HubCentre, Width = 30f, Length = 20f },
                Materials = new[] { Ingredient("meat"), Ingredient("salt"), new MaterialDefinition { Id = "iron", Name = "Iron", Tier = "E", SellValue = 1 } },
                MealRecipes = recipes,
                Kitchens = new[] { kitchen },
            };
        }

        private static SimulationWorld World(int meat = 4, int salt = 4, Vec3? at = null, int gold = 0)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, at ?? KitchenAt);
            world.GrantMaterial(P, "meat", meat);
            world.GrantMaterial(P, "salt", salt);
            world.SetGoldForTesting(P, gold);
            Step(world);
            return world;
        }

        private static void Step(SimulationWorld world, PlayerAction action = default) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = action.IsNone ? PlayerCommand.None : new PlayerCommand(0f, 0f, action: action) });

        [Test]
        public void CookingUsesTheIngredientsAndGivesServingsThatCountAsRations()
        {
            var world = World();

            Step(world, PlayerAction.Cook("stew"));

            var state = world.GetPlayer(P);
            Assert.That(state.Materials["meat"], Is.EqualTo(3));
            Assert.That(state.Materials["salt"], Is.EqualTo(3));
            Assert.That(state.Food["stew@0"], Is.EqualTo(2));
            Assert.That(world.FoodById("stew@0").IsMeal, Is.True);
            Assert.That(world.PartyRations(), Is.EqualTo(2), "a serving is a ration");
            Assert.That(state.MealsCooked, Is.EqualTo(2));
        }

        [Test]
        public void AnUnknownRecipeOrMissingIngredientsOrNoKitchenIsRefused()
        {
            var unknown = World(gold: 0);
            Step(unknown, PlayerAction.Cook("roast"));
            Assert.That(unknown.GetPlayer(P).Food, Is.Empty, "the roast is not known");

            var short1 = World(meat: 1, salt: 0);
            Step(short1, PlayerAction.Cook("stew"));
            Assert.That(short1.GetPlayer(P).Food, Is.Empty);
            Assert.That(short1.GetPlayer(P).Materials["meat"], Is.EqualTo(1), "nothing spent");

            var away = World(at: HubCentre + new Vec3(8f, 0f, 0f));
            Step(away, PlayerAction.Cook("stew"));
            Assert.That(away.GetPlayer(P).Food, Is.Empty);
        }

        [Test]
        public void TheKeeperTeachesARecipeForGoldAndThenItCanBeCooked()
        {
            var world = World(gold: 150);

            Step(world, PlayerAction.LearnRecipe("roast"));
            Assert.That(world.KnowsRecipe(P, "roast"), Is.True);
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(50));
            Step(world, PlayerAction.LearnRecipe("roast"));
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(50), "not charged twice");
            Step(world, PlayerAction.Cook("roast"));
            Assert.That(world.GetPlayer(P).Food["roast@0"], Is.EqualTo(3));

            var poor = World(gold: 99);
            Step(poor, PlayerAction.LearnRecipe("roast"));
            Assert.That(poor.KnowsRecipe(P, "roast"), Is.False);
        }

        [Test]
        public void TheBuffGrowsAt25_50And100MealsCookedAndIsFixedIntoTheMeal()
        {
            Assert.That(new[] { 0, 24, 25, 49, 50, 99, 100, 500 }.Select(SimulationWorld.CookingBonusPercent), Is.EqualTo(new[] { 0, 0, 10, 10, 20, 20, 30, 30 }));

            var world = World(meat: 100, salt: 100);
            for (var i = 0; i < 13; i++) Step(world, PlayerAction.Cook("stew")); // 26 servings
            var food = world.GetPlayer(P).Food;
            Assert.That(food["stew@0"], Is.EqualTo(26), "the first 13 cooks were all cooked before 25 meals: 13 x 2 servings");

            Step(world, PlayerAction.Cook("stew")); // cooked with 26 meals behind them: +10%
            food = world.GetPlayer(P).Food;
            Assert.That(food["stew@10"], Is.EqualTo(2));
            Assert.That(food["stew@0"], Is.EqualTo(26), "an old meal keeps its old buff and does not stack with the new");
            Assert.That(world.FoodById("stew@30").Buff.Single().Amount, Is.EqualTo(3), "+2 at +30% rounds to 3");
            Assert.That(world.FoodById("stew@0").Buff.Single().Amount, Is.EqualTo(2));
        }

        [Test]
        public void MealsAreEatenAtCampLikeOtherFood()
        {
            var world = World();
            Step(world, PlayerAction.Cook("stew"));
            Step(world, PlayerAction.Cook("stew"));
            Assert.That(world.PartyRations(), Is.EqualTo(4));

            Assert.That(world.TakeRations(3), Is.True);

            Assert.That(world.PartyRations(), Is.Zero.Or.EqualTo(1), "a meal is eaten whole");
        }

        [Test]
        public void RecipesAndTheCookCountAreSavedAndSurviveASnapshot()
        {
            var world = World(gold: 200);
            Step(world, PlayerAction.LearnRecipe("roast"));
            Step(world, PlayerAction.Cook("stew"));

            var saved = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            Assert.That(saved.KnownRecipes, Is.EqualTo(new[] { "roast" }));
            Assert.That(saved.MealsCooked, Is.EqualTo(2));
            var again = new SimulationWorld(Config());
            again.AddPlayer(P, KitchenAt, saved);
            Assert.That(again.KnowsRecipe(P, "roast"), Is.True);
            Assert.That(again.FoodCount(P, "stew@0"), Is.EqualTo(2), "meals are kept forever");

            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(copy.GetPlayer(P).KnownRecipes, Is.EqualTo(new[] { "roast" }));
            Assert.That(copy.GetPlayer(P).MealsCooked, Is.EqualTo(2));
            Assert.That(copy.GetPlayer(P).Food["stew@0"], Is.EqualTo(2));
        }

        [Test]
        public void ABadRecipeIsRefused()
        {
            var config = Config();
            ((MealRecipeDefinition)config.MealRecipes[0]).Ingredients.Add(new RecipeIngredient { MaterialId = "iron", Count = 1 });
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config), "iron is not an ingredient");

            config = Config();
            config.MealRecipes[0].Buff.Clear();
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config), "a meal needs a buff");
        }
    }
}
