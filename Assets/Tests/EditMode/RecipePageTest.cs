using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Recipe pages in the overworld (ticket 145): read once per character, teaching a gear or meal recipe that then works at any smith or kitchen.</summary>
    public class RecipePageTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 SmithAt = new Vec3(-80f, 0f, 0f);
        private static readonly Vec3 KitchenAt = new Vec3(-80f, 0f, 10f);

        private static SimulationConfig Config()
        {
            var overworld = new OverworldDefinition { LeakRadius = 10f, PlanRecipePages = true, TownRadius = 20f };
            overworld.Gates.Add(new GateSite { GateId = "easy", Entrance = new Vec3(300f, 0f, 0f), Region = "g", KnownFromStart = true });
            overworld.Gates.Add(new GateSite { GateId = "hard", Entrance = new Vec3(0f, 0f, 300f), Region = "g", KnownFromStart = true });
            var taught = new GearRecipeDefinition { Id = "taught", OutputGearId = "blade", Fee = 0 };
            taught.Materials.Add(new RecipeIngredient { MaterialId = "iron", Count = 1 });
            var secret = new GearRecipeDefinition { Id = "secret", OutputGearId = "blade", Fee = 0, FoundOnly = true };
            secret.Materials.Add(new RecipeIngredient { MaterialId = "iron", Count = 1 });
            var smith = new SmithDefinition { Id = "smith", Name = "Smith", Position = SmithAt, Radius = 2f };
            smith.RecipeIds.Add("taught");

            MealRecipeDefinition Meal(string id, bool known)
            {
                var recipe = new MealRecipeDefinition { Id = id, Name = id, Servings = 2, KnownFromStart = known, Price = known ? 0 : 100 };
                recipe.Ingredients.Add(new RecipeIngredient { MaterialId = "lemon", Count = 1 });
                recipe.Buff.Add(new StatBonus(Stat.Luck, 2));
                return recipe;
            }
            var kitchen = new KitchenDefinition { Id = "inn", Name = "Inn", Position = KitchenAt, Radius = 2f };
            kitchen.RecipesForSale.Add("sold");
            return new SimulationConfig
            {
                TickRate = 60,
                Progression = new ProgressionDefinition { Ranks = ProgressionDefinition.GameRanks(), LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
                Hub = new HubDefinition { Centre = new Vec3(-80f, 0f, 0f), Width = 40f, Length = 30f },
                Overworld = overworld,
                Gates = new[]
                {
                    new GateDefinition { Id = "easy", Name = "easy", Rank = "E", Rooms = { new RoomDefinition() } },
                    new GateDefinition { Id = "hard", Name = "hard", Rank = "B", Rooms = { new RoomDefinition() } },
                },
                Gear = new[] { new GearDefinition { Id = "blade", Name = "Blade", Slot = GearSlot.Weapon, Rarity = Rarity.Common, Tags = System.Array.Empty<string>(), SellValue = 50 } },
                Materials = new[] { new MaterialDefinition { Id = "iron", Name = "Iron", Tier = "E", SellValue = 1 }, new MaterialDefinition { Id = "lemon", Name = "Lemon", Tier = "E", SellValue = 1, IsIngredient = true } },
                GearRecipes = new[] { taught, secret },
                Smiths = new[] { smith },
                MealRecipes = new[] { Meal("start", true), Meal("sold", false), Meal("hidden", false) },
                Kitchens = new[] { kitchen },
            };
        }

        private static void Step(SimulationWorld world, PlayerAction action = default) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = action.IsNone ? PlayerCommand.None : new PlayerCommand(0f, 0f, action: action) });

        private static SimulationWorld WorldAt(RecipePage page, SimulationConfig config = null)
        {
            var world = new SimulationWorld(config ?? Config());
            world.AddPlayer(P, page.Position);
            Step(world);
            return world;
        }

        [Test]
        public void EveryRecipeNoSmithTeachesAndNoKitchenSellsGetsAPage()
        {
            var world = new SimulationWorld(Config());

            var pages = world.RecipePages;

            Assert.That(pages.Select(p => p.GearRecipeId ?? p.MealRecipeId), Is.EquivalentTo(new[] { "secret", "hidden" }), "not the taught, the sold or the known-from-start ones");
            Assert.That(pages.Select(p => p.Id).Distinct().Count(), Is.EqualTo(2));
            Assert.That(world.RecipePages.Select(p => p.Position), Is.EqualTo(new SimulationWorld(Config()).RecipePages.Select(p => p.Position)), "the same on every machine");
        }

        [Test]
        public void ThePagesGoRoundTheHighestRankGatesFirst()
        {
            var world = new SimulationWorld(Config());
            var secret = world.RecipePages.Single(p => p.GearRecipeId == "secret");

            Assert.That(secret.Position.Z, Is.GreaterThan(200f), "the gear recipe lies by the harder gate, at z 300");
        }

        [Test]
        public void ReadingAGearPageTeachesTheRecipeOnceAndItThenWorksAtTheSmith()
        {
            var world = new SimulationWorld(Config());
            var page = world.RecipePages.Single(p => p.GearRecipeId == "secret");
            world.AddPlayer(P, page.Position);
            world.GrantMaterial(P, "iron", 3);
            Step(world);
            Assert.That(world.HasReadPage(P, page), Is.False);

            Step(world, PlayerAction.ReadPage(page.Id));

            Assert.That(world.HasReadPage(P, page), Is.True);
            Assert.That(world.GetPlayer(P).KnownGearRecipes, Is.EqualTo(new[] { "secret" }));
            Step(world, PlayerAction.ReadPage(page.Id));
            Assert.That(world.GetPlayer(P).KnownGearRecipes.Count, Is.EqualTo(1), "a second read does nothing");

            world.PlacePlayer(P, SmithAt);
            Step(world);
            Step(world, PlayerAction.Craft("secret", 50));
            Assert.That(world.GetPlayer(P).Bag.Count, Is.EqualTo(1), "the found recipe works at the smith");
        }

        [Test]
        public void ReadingAMealPageTeachesTheRecipeAndItThenWorksAtAKitchen()
        {
            var world = new SimulationWorld(Config());
            var page = world.RecipePages.Single(p => p.MealRecipeId == "hidden");
            world.AddPlayer(P, page.Position);
            world.GrantMaterial(P, "lemon", 2);
            Step(world);
            Assert.That(world.KnowsRecipe(P, "hidden"), Is.False);

            Step(world, PlayerAction.ReadPage(page.Id));

            Assert.That(world.KnowsRecipe(P, "hidden"), Is.True);
            world.PlacePlayer(P, KitchenAt);
            Step(world);
            Step(world, PlayerAction.Cook("hidden"));
            Assert.That(world.GetPlayer(P).Food.Keys, Has.Member("hidden@0"));
        }

        [Test]
        public void APageOutOfReachOrAnotherPagesIdTeachesNothing()
        {
            var world = new SimulationWorld(Config());
            var far = world.RecipePages.First();
            var other = world.RecipePages.Last();
            world.AddPlayer(P, new Vec3(-60f, 0f, 0f));
            Step(world);
            Step(world, PlayerAction.ReadPage(far.Id));
            Assert.That(world.GetPlayer(P).KnownGearRecipes, Is.Empty);

            world.PlacePlayer(P, far.Position);
            Step(world);
            Step(world, PlayerAction.ReadPage(other.Id));
            Assert.That(world.GetPlayer(P).KnownGearRecipes, Is.Empty);
            Assert.That(world.GetPlayer(P).KnownRecipes, Is.Empty);
        }

        [Test]
        public void ThePagesAreFoundOncePerCharacterAndKeptInTheSave()
        {
            var config = Config();
            var world = new SimulationWorld(config);
            var page = world.RecipePages.Single(p => p.MealRecipeId == "hidden");
            world.AddPlayer(P, page.Position);
            Step(world);
            Step(world, PlayerAction.ReadPage(page.Id));

            var saved = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            var again = new SimulationWorld(config);
            again.AddPlayer(P, page.Position, saved);

            Assert.That(again.HasReadPage(P, again.RecipePages.Single(p => p.MealRecipeId == "hidden")), Is.True, "greyed for a character who has it");
            var other = new SimulationWorld(config);
            other.AddPlayer(new PlayerId(2), page.Position);
            Assert.That(other.HasReadPage(new PlayerId(2), other.RecipePages.Single(p => p.MealRecipeId == "hidden")), Is.False, "another character has not");
        }
    }
}
