using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ingredients for cooking (ticket 133): materials with a flag, gathered, bought and dropped.</summary>
    public class IngredientTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly Vec3 ShopAt = new Vec3(0f, 0f, 0f);

        private static readonly RaceDefinition Beasts = new RaceDefinition { Id = "beasts", Name = "Beasts", IngredientId = "meat" };
        private static readonly RaceDefinition Dragons = new RaceDefinition { Id = "dragons", Name = "Dragons", RareIngredientId = "pepper" };

        private static MaterialDefinition Ingredient(string id, string tier = "E", bool gathered = false, int price = 0) =>
            new MaterialDefinition { Id = id, Name = id, Tier = tier, SellValue = 3, IsIngredient = true, Gathered = gathered, Price = price };

        private static EnemyDefinition Enemy(RaceDefinition race, bool boss = false, bool elite = false) => new EnemyDefinition
        {
            Name = "Foe", MaxHealth = 10, MoveSpeed = 0f, AttackDamage = 0, XpReward = 0, Race = race,
            Boss = boss ? new BossDefinition { Attacks = { new BossAttackDefinition { Kind = BossAttackKind.Slam, Damage = 1, WindupSeconds = 0.5f, CooldownSeconds = 1f, Radius = 1f } } } : null,
            Elite = elite ? new EliteDefinition { Id = "e", Name = "Elite" } : null,
        };

        private static SimulationConfig Config()
        {
            var overworld = new OverworldDefinition { LeakRadius = 10f, PlanGatherSpots = true, TownRadius = 20f };
            overworld.Gates.Add(new GateSite { GateId = "easy", Entrance = new Vec3(300f, 0f, 0f), Region = "g", KnownFromStart = true });
            overworld.Gates.Add(new GateSite { GateId = "hard", Entrance = new Vec3(0f, 0f, 300f), Region = "g", KnownFromStart = true });
            var shop = new ShopDefinition { Id = "market", Name = "Market", Position = ShopAt, Radius = 3f, SellPercent = 50 };
            shop.Stock.Add("flour");
            return new SimulationConfig
            {
                TickRate = 10, DayLengthMinutes = 1f,
                Progression = new ProgressionDefinition { Ranks = ProgressionDefinition.GameRanks() },
                Gates = new[]
                {
                    new GateDefinition { Id = "easy", Name = "easy", Rank = "E", Rooms = { new RoomDefinition() } },
                    new GateDefinition { Id = "hard", Name = "hard", Rank = "B", Rooms = { new RoomDefinition() } },
                },
                Hub = new HubDefinition { Centre = new Vec3(-80f, 0f, 0f), Width = 20f, Length = 16f },
                Overworld = overworld,
                Shops = new[] { shop },
                Materials = GatherSpotPlanner.Kinds.SelectMany(k => new[] { "e", "c" }.Select(t => new MaterialDefinition { Id = $"{k}-{t}", Name = k, Tier = t.ToUpperInvariant() }))
                    .Concat(new[] { Ingredient("lemon", gathered: true), Ingredient("olive", gathered: true), Ingredient("orange", "C", gathered: true), Ingredient("flour", price: 8), Ingredient("meat"), Ingredient("pepper", "A") }).ToArray(),
            };
        }

        private static void Step(SimulationWorld world, PlayerAction action = default) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [A] = action.IsNone ? PlayerCommand.None : new PlayerCommand(0f, 0f, action: action) });

        [Test]
        public void GatheredIngredientsGetSpotsInTheTownAndOneEachAtTheGates()
        {
            var world = new SimulationWorld(Config());

            var ids = world.GatherSpots.Select(s => s.MaterialId).ToList();

            Assert.That(ids, Has.Member("lemon").And.Member("olive"), "the town has every common one");
            Assert.That(ids.Count(i => i == "orange"), Is.EqualTo(1), "the harder gate's spot is a rare one, inside its leak zone");
            Assert.That(world.GatherSpots.Single(s => s.MaterialId == "orange").Id, Does.Contain("hard"));
            Assert.That(world.GatherSpots.Count(s => s.Id.Contains("easy") && !GatherSpotPlanner.Kinds.Any(k => s.MaterialId.StartsWith(k))), Is.EqualTo(1), "one ingredient spot at the easy gate");
        }

        [Test]
        public void GatheringAnIngredientSpotGivesThatIngredient()
        {
            var world = new SimulationWorld(Config());
            var spot = world.GatherSpots.First(s => s.MaterialId == "lemon");
            world.AddPlayer(A, spot.Position);
            Step(world);

            Step(world, PlayerAction.Gather());

            Assert.That(world.MaterialCount(A, "lemon"), Is.InRange(2, 4));
        }

        [Test]
        public void TheMarketSellsAnIngredientForItsPrice()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, ShopAt);
            world.SetGoldForTesting(A, 20);
            Step(world);

            Step(world, PlayerAction.Buy("flour"));

            Assert.That(world.MaterialCount(A, "flour"), Is.EqualTo(1));
            Assert.That(world.GetPlayer(A).Gold, Is.EqualTo(12));
            Step(world, PlayerAction.Buy("flour"));
            Step(world, PlayerAction.Buy("flour"));
            Assert.That(world.MaterialCount(A, "flour"), Is.EqualTo(2), "the third is more than the gold left allows");
            Step(world, PlayerAction.Buy("lemon"));
            Assert.That(world.MaterialCount(A, "lemon"), Is.Zero, "not on sale here");
        }

        [Test]
        public void ARaceDropsItsIngredientAboutOneKillInThreeAndABossGivesMore()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, Vec3.Zero);
            for (var i = 0; i < 300; i++)
            {
                world.DamageEnemy(world.SpawnEnemy(Enemy(Beasts), new Vec3(1f, 0f, 0f)), A, 1000);
                Step(world);
            }
            Assert.That(world.MaterialCount(A, "meat"), Is.InRange(65, 135), "about 1 in 3");

            var before = world.MaterialCount(A, "meat");
            world.DamageEnemy(world.SpawnEnemy(Enemy(Beasts, boss: true), new Vec3(1f, 0f, 0f)), A, 1000);
            Step(world);
            Assert.That(world.MaterialCount(A, "meat") - before, Is.InRange(2, 3));
        }

        [Test]
        public void ARareIngredientComesOnlyFromElitesAndBosses()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, Vec3.Zero);
            for (var i = 0; i < 60; i++)
            {
                world.DamageEnemy(world.SpawnEnemy(Enemy(Dragons), new Vec3(1f, 0f, 0f)), A, 1000);
                Step(world);
            }
            Assert.That(world.MaterialCount(A, "pepper"), Is.Zero, "plain kills give none");

            world.DamageEnemy(world.SpawnEnemy(Enemy(Dragons, elite: true), new Vec3(1f, 0f, 0f)), A, 1000);
            Step(world);
            world.DamageEnemy(world.SpawnEnemy(Enemy(Dragons, boss: true), new Vec3(1f, 0f, 0f)), A, 1000);
            Step(world);
            Assert.That(world.MaterialCount(A, "pepper"), Is.EqualTo(2));
        }

        [Test]
        public void IngredientsStackAndSaveLikeMaterials()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, Vec3.Zero);
            world.GrantMaterial(A, "meat", 3);
            world.GrantMaterial(A, "lemon", 2);
            Step(world);

            var saved = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(A)));
            var again = new SimulationWorld(Config());
            again.AddPlayer(A, Vec3.Zero, saved);

            Assert.That(again.MaterialCount(A, "meat"), Is.EqualTo(3));
            Assert.That(again.MaterialCount(A, "lemon"), Is.EqualTo(2));
        }
    }
}
