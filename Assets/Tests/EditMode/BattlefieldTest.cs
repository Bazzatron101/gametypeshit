using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 111: the Battlefield, the C to B rank-up gate, and what taking its quest changes.</summary>
    public class BattlefieldTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static SimulationConfig Content()
        {
            var assets = UnityEditor.AssetDatabase.FindAssets("t:GameContentAsset")
                .Select(guid => UnityEditor.AssetDatabase.LoadAssetAtPath<HunterSystem.Game.GameContentAsset>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            var config = new SimulationConfig();
            assets[0].ApplyTo(config);
            return config;
        }

        [Test]
        public void TheBattlefieldIsARankCRaidGateWithTheGoblinKingGoblinsAndSkeletons()
        {
            var config = Content();
            var gate = config.Gates.Single(g => g.Id == "battlefield");

            Assert.That(gate.Rank, Is.EqualTo("C"));
            Assert.That(gate.Raid, Is.Not.Null, "he keeps his crystal phase and blast (ADR 0023)");
            Assert.That(gate.Raid.PlayersPerCrystal, Is.EqualTo(2), "scaled to a normal party: one crystal for each two");
            Assert.That(gate.RankUpQuest, Is.Not.Null);
            var enemies = gate.Rooms.SelectMany(r => r.Spawns).Select(s => s.Enemy).ToList();
            Assert.That(enemies.Any(e => e.Race?.Id == "goblins"), Is.True);
            Assert.That(enemies.Any(e => e.Race?.Id == "skeletons"), Is.True);
            Assert.That(enemies.Single(e => e.Boss != null).Name, Is.EqualTo("Goblin King"));
            Assert.That(config.Gates.Any(g => g.Id == "goblin-king-raid"), Is.False, "his old raid is retired");
            Assert.That(config.Gates.Count(g => g.Raid != null && g.Rooms.SelectMany(r => r.Spawns).Any(s => s.Enemy.Name == "Goblin King")), Is.EqualTo(1), "used by no other gate");
        }

        [Test]
        public void TheQuestEnragesTheKingAtSixtyFivePercentInsteadOfFifty()
        {
            var quest = Content().Gates.Single(g => g.Id == "battlefield").RankUpQuest;
            Assert.That(quest.BossEnrageAtHealthPercent, Is.EqualTo(65));
        }

        private static readonly EnemyDefinition Boss = new EnemyDefinition
        {
            Name = "King", MaxHealth = 1000, MoveSpeed = 0f, AttackDamage = 0, XpReward = 0,
            Boss = new BossDefinition { EnrageAtHealthPercent = 50, Attacks = { new BossAttackDefinition { Kind = BossAttackKind.Slam, Damage = 1, WindupSeconds = 0.5f, CooldownSeconds = 1f, Radius = 1f } } },
        };

        private static SimulationWorld InGate(bool quest)
        {
            var gate = new GateDefinition
            {
                Id = "g", Name = "G", Rank = "E", RankUpQuest = new RankUpQuestDefinition { BossEnrageAtHealthPercent = 65 },
                Rooms = { new RoomDefinition { Width = 20f, Length = 20f, Spawns = { new RoomSpawn(Boss, Vec3.Zero) } } },
            };
            var world = new SimulationWorld(new SimulationConfig
            {
                TickRate = 60, PlayerMaxHealth = 100000, Gates = new[] { gate },
                Progression = new ProgressionDefinition { Ranks = ProgressionDefinition.GameRanks() },
            });
            world.AddPlayer(P, Vec3.Zero);
            world.SetWorldOwner(P);
            world.StartGate("g", quest);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        [Test]
        public void WithTheQuestTheBossEnragesAtSixtyFiveAndWithoutItAtFifty()
        {
            foreach (var (quest, expectedEnragedAt60) in new[] { (true, true), (false, false) })
            {
                var world = InGate(quest);
                var boss = world.EnemyIds.Single(id => world.GetEnemy(id).Definition.Boss != null);
                world.DamageEnemy(boss, P, 400); // down to 60 %
                world.Step(new Dictionary<PlayerId, PlayerCommand>());
                Assert.That(world.GetEnemy(boss).IsEnraged, Is.EqualTo(expectedEnragedAt60), $"quest taken: {quest}");
            }
        }

        [Test]
        public void AGateCanRequireAStorySceneBeforeItCanBeEntered()
        {
            var overworld = new OverworldDefinition { EntranceRadius = 3f };
            overworld.Gates.Add(new GateSite { GateId = "watchtower", Entrance = new Vec3(-60f, 0f, 0f), Region = "r", KnownFromStart = true, RequiresSceneId = "watchtower" });
            var config = new SimulationConfig
            {
                TickRate = 60, Overworld = overworld,
                Gates = new[] { new GateDefinition { Id = "watchtower", Name = "Watchtower", Rooms = { new RoomDefinition() } } },
                Hub = new HubDefinition { Centre = new Vec3(-80f, 0f, 0f), Width = 20f, Length = 16f, BoardOffset = new Vec3(0f, 0f, 6f) },
                StoryScenes = new[] { new StorySceneDefinition { Id = "watchtower", Trigger = StoryTrigger.GateCleared, GateId = "other" } },
            };
            var world = new SimulationWorld(config);
            world.AddPlayer(P, world.HubJoinPosition(P));
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            Assert.That(world.IsGateOpenToEnter("watchtower", out var why), Is.False);
            Assert.That(why, Is.Not.Null);
            world.SetSeenStoryScenes(new[] { "watchtower" });
            Assert.That(world.IsGateOpenToEnter("watchtower", out _), Is.True);
        }

        [Test]
        public void TheContentHasTheQuestSceneAndTheWatchtowerScene()
        {
            var assets = UnityEditor.AssetDatabase.FindAssets("t:GameContentAsset")
                .Select(guid => UnityEditor.AssetDatabase.LoadAssetAtPath<HunterSystem.Game.GameContentAsset>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            var scenes = assets[0].Scenes.ToList();
            Assert.That(scenes.Any(s => s.Trigger == StoryTrigger.RankUpQuestTaken && s.Gate != null && s.Gate.Id == "battlefield"), Is.True);
            Assert.That(scenes.Any(s => s.Id == "watchtower" && s.Trigger == StoryTrigger.GateCleared && s.Gate.Id == "battlefield"), Is.True, "any clear starts the Watchtower event");
        }
    }
}
