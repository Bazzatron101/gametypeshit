using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Meal buffs at camp (ticket 135): the party votes on one meal; everyone eats a serving and gets its buff until the next camp.</summary>
    public class MealBuffTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);
        private static readonly PlayerId C = new PlayerId(3);
        private static readonly PlayerId D = new PlayerId(4);

        private static MealRecipeDefinition Recipe(string id, Stat stat, int amount)
        {
            var recipe = new MealRecipeDefinition { Id = id, Name = id, Servings = 2, KnownFromStart = true };
            recipe.Ingredients.Add(new RecipeIngredient { MaterialId = "meat", Count = 1 });
            recipe.Buff.Add(new StatBonus(stat, amount));
            return recipe;
        }

        private static SimulationConfig Config()
        {
            var gate = new GateDefinition { Id = "cellar", Name = "Cellar", StairsRoom = 0, StairsOffset = new Vec3(0f, 0f, 2f) };
            gate.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            var lower = new GateDefinition();
            lower.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            gate.Floors.Add(lower);
            return new SimulationConfig
            {
                TickRate = 60, PlayerMaxHealth = 100, PlayerMaxMana = 100,
                Foods = new[] { new FoodDefinition { Id = "ration", Name = "Ration", Rations = 1 } },
                CampingGear = new[] { new CampingGearDefinition { Id = "kit", Name = "Kit", WearPerCamp = 10 } },
                Hub = new HubDefinition { Centre = new Vec3(0f, 0f, -60f), Width = 30f, Length = 20f },
                Materials = new[] { new MaterialDefinition { Id = "meat", Name = "Meat", Tier = "E", SellValue = 1, IsIngredient = true } },
                MealRecipes = new[] { Recipe("vit", Stat.Vitality, 4), Recipe("str", Stat.Strength, 2) },
                Gates = new[] { gate },
            };
        }

        /// <summary>A party in the gate; the gate starts after the meals are in the packs, so the entrance vote can open.</summary>
        private static SimulationWorld Party(int hunters, int vitServings, int strServings = 0, int plain = 10)
        {
            var world = new SimulationWorld(Config());
            for (var i = 1; i <= hunters; i++) world.AddPlayer(new PlayerId(i), Vec3.Zero);
            if (vitServings > 0) world.GrantFood(A, "vit@0", vitServings);
            if (strServings > 0) world.GrantFood(A, "str@0", strServings);
            if (plain > 0) world.GrantFood(A, "ration", plain);
            world.GrantCampingKit(A, "kit");
            Step(world);
            world.StartGate("cellar");
            Step(world, 2);
            return world;
        }

        private static void Step(SimulationWorld world, int ticks = 1, params (PlayerId who, PlayerAction action)[] say)
        {
            for (var i = 0; i < ticks; i++)
            {
                var commands = new Dictionary<PlayerId, PlayerCommand>();
                if (i == 0) foreach (var (who, action) in say) commands[who] = new PlayerCommand(0f, 0f, action: action);
                world.Step(commands);
            }
        }

        private static void Say(SimulationWorld world, PlayerId who, PlayerAction action) => Step(world, 1, (who, action));

        private static void SkipTheEntrance(SimulationWorld world)
        {
            foreach (var id in world.PlayerIds) if (world.IsEntranceMealOpen) Say(world, id, PlayerAction.MealVote(null));
        }

        private static void ToTheStairs(SimulationWorld world)
        {
            foreach (var id in world.PlayerIds) world.PlacePlayer(id, world.Gate.StairsDown.Value);
            Step(world, 2);
        }

        private static void Hurt(SimulationWorld world)
        {
            foreach (var id in world.PlayerIds) world.DamagePlayerForTesting(id, 80);
            Step(world);
        }

        [Test]
        public void EveryoneGetsTheChosenMealsBuffAndEatsAServingAsTheirRation()
        {
            var world = Party(2, vitServings: 2);
            SkipTheEntrance(world);
            ToTheStairs(world);

            Say(world, A, PlayerAction.MealVote("vit@0"));
            Say(world, B, PlayerAction.MealVote("vit@0"));
            Say(world, A, PlayerAction.CampVote(true));
            Say(world, B, PlayerAction.CampVote(true));

            foreach (var id in world.PlayerIds)
            {
                var state = world.GetPlayer(id);
                Assert.That(state.MealName, Is.EqualTo("vit"));
                Assert.That(state.MealStats[Stat.Vitality], Is.EqualTo(4));
                Assert.That(state.MealPercent, Is.EqualTo(100));
                Assert.That(state.MaxHealth, Is.EqualTo(140), "Vitality +4 is 40 more health");
            }
            Assert.That(world.FoodCount(A, "vit@0"), Is.Zero, "a serving each");
            Assert.That(world.FoodCount(A, "ration"), Is.EqualTo(10), "no plain food was needed");
        }

        [Test]
        public void ThreeServingsForFourHuntersGiveThreeQuartersOfTheBuffAndTheHealing()
        {
            var world = Party(4, vitServings: 3);
            SkipTheEntrance(world);
            Hurt(world);
            ToTheStairs(world);
            var hurt = world.GetPlayer(A).Health;

            foreach (var id in world.PlayerIds) Say(world, id, PlayerAction.MealVote("vit@0"));
            foreach (var id in world.PlayerIds) Say(world, id, PlayerAction.CampVote(true));

            var state = world.GetPlayer(B);
            Assert.That(state.MealPercent, Is.EqualTo(75));
            Assert.That(state.MealStats[Stat.Vitality], Is.EqualTo(3), "75% of +4");
            Assert.That(state.Health, Is.EqualTo(hurt + (130 - hurt) * 75 / 100).Within(1), "75% of the healing");
            Assert.That(world.FoodCount(A, "ration"), Is.EqualTo(9), "plain food made up the fourth ration");
        }

        [Test]
        public void ATieGoesToTheHostsMealAndNoMealVotesMeansNoBuff()
        {
            var world = Party(2, vitServings: 2, strServings: 2);
            SkipTheEntrance(world);
            ToTheStairs(world);
            Say(world, A, PlayerAction.MealVote("str@0"));
            Say(world, B, PlayerAction.MealVote("vit@0"));
            Say(world, A, PlayerAction.CampVote(true));
            Say(world, B, PlayerAction.CampVote(true));
            Assert.That(world.GetPlayer(A).MealName, Is.EqualTo("str"), "the host's choice wins a tie");

            var plain = Party(2, vitServings: 2);
            SkipTheEntrance(plain);
            ToTheStairs(plain);
            Say(plain, A, PlayerAction.CampVote(true));
            Say(plain, B, PlayerAction.CampVote(true));
            Assert.That(plain.GetPlayer(A).MealName, Is.Null, "plain food only: no buff");
            Assert.That(plain.FoodCount(A, "vit@0"), Is.EqualTo(2), "the meals are kept");
        }

        [Test]
        public void ANewMealReplacesTheOldAndPushingOnKeepsIt()
        {
            var pushed = Party(1, vitServings: 1);
            Say(pushed, A, PlayerAction.MealVote("vit@0")); // eaten at the entrance
            ToTheStairs(pushed);
            Say(pushed, A, PlayerAction.CampVote(false)); // push on: the buff stays
            Assert.That(pushed.Gate.Floor, Is.EqualTo(1));
            Assert.That(pushed.GetPlayer(A).MealName, Is.EqualTo("vit"));
            Assert.That(pushed.GetPlayer(A).MealStats[Stat.Vitality], Is.EqualTo(4));

            var replaced = Party(1, vitServings: 1, strServings: 1);
            Say(replaced, A, PlayerAction.MealVote("vit@0"));
            ToTheStairs(replaced);
            Say(replaced, A, PlayerAction.MealVote("str@0"));
            Say(replaced, A, PlayerAction.CampVote(true));
            var state = replaced.GetPlayer(A);
            Assert.That(state.MealName, Is.EqualTo("str"));
            Assert.That(state.MealStats[Stat.Vitality], Is.Zero, "replaced, not added to");
            Assert.That(state.MealStats[Stat.Strength], Is.EqualTo(2));
        }

        [Test]
        public void AMealAtTheEntranceGivesTheBuffWithNoHealingAndSkipClosesTheVote()
        {
            var world = Party(2, vitServings: 2);
            Assert.That(world.IsEntranceMealOpen, Is.True);
            Hurt(world);
            var hurt = world.GetPlayer(A).Health;

            Say(world, A, PlayerAction.MealVote("vit@0"));
            Assert.That(world.IsEntranceMealOpen, Is.True, "B has not voted");
            Say(world, B, PlayerAction.MealVote("vit@0"));

            Assert.That(world.IsEntranceMealOpen, Is.False);
            Assert.That(world.GetPlayer(A).MealStats[Stat.Vitality], Is.EqualTo(4));
            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(hurt), "no healing from an entrance meal");
            Assert.That(world.FoodCount(A, "vit@0"), Is.Zero);

            var skipped = Party(2, vitServings: 2);
            SkipTheEntrance(skipped);
            Assert.That(skipped.IsEntranceMealOpen, Is.False);
            Assert.That(skipped.GetPlayer(A).MealName, Is.Null);
            Assert.That(skipped.FoodCount(A, "vit@0"), Is.EqualTo(2));
        }

        [Test]
        public void NoEntranceVoteWithoutAMealAndTheBuffEndsWithTheRun()
        {
            var none = Party(1, vitServings: 0);
            Assert.That(none.IsEntranceMealOpen, Is.False);

            var world = Party(1, vitServings: 1);
            Say(world, A, PlayerAction.MealVote("vit@0"));
            Assert.That(world.GetPlayer(A).MealName, Is.EqualTo("vit"));
            world.LeaveGate(); // the run ends: the buff goes with it
            Step(world, 2);
            Assert.That(world.GetPlayer(A).MealName, Is.Null);
            Assert.That(world.GetPlayer(A).MaxHealth, Is.EqualTo(100));
            Assert.That(world.GetPlayer(A).MealStats[Stat.Vitality], Is.Zero);
        }

        [Test]
        public void TheBuffSurvivesASnapshot()
        {
            var world = Party(1, vitServings: 1);
            Say(world, A, PlayerAction.MealVote("vit@0"));

            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            Assert.That(copy.GetPlayer(A).MealName, Is.EqualTo("vit"));
            Assert.That(copy.GetPlayer(A).MealStats[Stat.Vitality], Is.EqualTo(4));
            Assert.That(copy.GetPlayer(A).MaxHealth, Is.EqualTo(140));
        }

        [Test]
        public void AVoteForAMealTheyDoNotHaveIsIgnored()
        {
            var world = Party(1, vitServings: 1);
            Say(world, A, PlayerAction.MealVote("str@0"));
            Assert.That(world.IsEntranceMealOpen, Is.True);
            Assert.That(world.EntranceMealVotes, Is.Empty);
        }
    }
}
