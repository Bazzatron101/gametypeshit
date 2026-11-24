using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>A quest's reward table (ticket 115): the scroll for each class, once per character.</summary>
    public class QuestScrollTest
    {
        private static readonly PlayerId P1 = new PlayerId(1), P2 = new PlayerId(2);
        private static readonly Vec3 HubCentre = new Vec3(0f, 0f, -60f);

        private static ScrollDefinition Scroll(string skill, params string[] classes) => new ScrollDefinition
        {
            Id = "scroll-" + skill, Name = "Scroll of " + skill, SkillId = skill, SellValue = 40, ClassIds = classes,
        };

        private static SimulationConfig Config(bool withTable = true)
        {
            var gate = new GateDefinition
            {
                Id = "den", Name = "Den",
                Rooms =
                {
                    new RoomDefinition { Width = 10f, Length = 10f },
                    new RoomDefinition
                    {
                        Width = 10f, Length = 10f,
                        Spawns = { new RoomSpawn(new EnemyDefinition { Name = "Chief", MaxHealth = 10, Boss = new BossDefinition { Attacks = { new BossAttackDefinition { Kind = BossAttackKind.Slam, Damage = 1, WindupSeconds = 1f, CooldownSeconds = 2f, Radius = 1f } } } }, Vec3.Zero) },
                    },
                },
            };
            gate.RewardPool.Add(new ModifierDefinition { Id = "ember", Name = "ember", AppliesToTag = "fire", DamagePercent = 10, SellValue = 100 });
            if (withTable)
            {
                gate.ClassScrollIds["mage"] = "scroll-zap";
                gate.ClassScrollIds["brute"] = "scroll-smash";
                gate.ClassScrollIds["rogue"] = ""; // not picked yet: nothing
            }
            return new SimulationConfig
            {
                TickRate = 60,
                PlayerMaxHealth = 1000,
                ScrollChancePercent = 0,
                Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
                Hub = new HubDefinition { Centre = HubCentre, Width = 30f, Length = 20f },
                Classes = new[] { new ClassDefinition { Id = "mage", Name = "mage" }, new ClassDefinition { Id = "brute", Name = "brute" }, new ClassDefinition { Id = "rogue", Name = "rogue" } },
                Skills = new[]
                {
                    new SkillDefinition { Id = "zap", Name = "zap", ClassId = "mage", Effect = SkillEffectKind.Area, Radius = 2f },
                    new SkillDefinition { Id = "smash", Name = "smash", ClassId = "brute", Effect = SkillEffectKind.Area, Radius = 2f },
                },
                Scrolls = new[] { Scroll("zap", "mage"), Scroll("smash", "brute") },
                Gates = new[] { gate },
            };
        }

        private static List<SimulationEvent> ClearTogether(SimulationWorld world, params PlayerId[] players)
        {
            var none = new Dictionary<PlayerId, PlayerCommand>();
            world.Step(none);
            world.StartGate("den");
            foreach (var p in players) world.PlacePlayer(p, new Vec3(0f, 0f, 10f));
            world.Step(none);
            world.DamageEnemy(world.EnemyIds.Single(), players[0], 100);
            world.Step(none);
            return world.Events.ToList();
        }

        private static SimulationWorld WorldOf(SimulationConfig config, params (PlayerId id, string classId)[] hunters)
        {
            var world = new SimulationWorld(config);
            foreach (var (id, classId) in hunters) world.AddPlayer(id, HubCentre, new CharacterRecord { ClassId = classId, Level = 1 });
            return world;
        }

        [Test]
        public void EachClassGetsItsOwnScrollFromTheSameQuest()
        {
            var world = WorldOf(Config(), (P1, "mage"), (P2, "brute"));

            var events = ClearTogether(world, P1, P2);

            Assert.That(events.OfType<GateRewardGranted>().Where(e => e.Reward is ScrollDefinition).ToDictionary(e => e.Player, e => e.Reward.Id),
                Is.EqualTo(new Dictionary<PlayerId, string> { [P1] = "scroll-zap", [P2] = "scroll-smash" }));
            Assert.That(world.GetPlayer(P1).Scrolls.Select(s => s.Id), Is.EqualTo(new[] { "scroll-zap" }));
            Assert.That(world.GetPlayer(P2).Scrolls.Select(s => s.Id), Is.EqualTo(new[] { "scroll-smash" }));
        }

        [Test]
        public void AnEmptyOrMissingEntryGivesNothing()
        {
            var world = WorldOf(Config(), (P1, "rogue"));
            Assert.That(ClearTogether(world, P1).OfType<GateRewardGranted>().Where(e => e.Reward is ScrollDefinition), Is.Empty);

            var noTable = WorldOf(Config(withTable: false), (P1, "mage"));
            Assert.That(ClearTogether(noTable, P1).OfType<GateRewardGranted>().Where(e => e.Reward is ScrollDefinition), Is.Empty);
        }

        [Test]
        public void ASecondClearGivesNoScrollAndTheCharacterRemembersIt()
        {
            var config = Config();
            var first = WorldOf(config, (P1, "mage"));
            ClearTogether(first, P1);
            var saved = CharacterCodec.Decode(CharacterCodec.Encode(first.CaptureCharacter(P1)));
            Assert.That(saved.QuestRewards, Is.EqualTo(new[] { "den" }));

            var again = new SimulationWorld(config);
            again.AddPlayer(P1, HubCentre, saved);
            var events = ClearTogether(again, P1);

            Assert.That(events.OfType<GateRewardGranted>().Where(e => e.Reward is ScrollDefinition), Is.Empty, "repeats give normal loot only");
            Assert.That(again.GetPlayer(P1).Scrolls.Count, Is.EqualTo(1), "the one scroll from the first clear is still held");
        }

        [Test]
        public void AGuestKeepsTheirOwnRewardInTheirOwnSave()
        {
            var config = Config();
            var world = WorldOf(config, (P1, "mage"), (P2, "brute"));
            ClearTogether(world, P1, P2);

            var guest = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P2)));

            Assert.That(guest.Scrolls, Is.EqualTo(new[] { "scroll-smash" }));
            Assert.That(guest.QuestRewards, Is.EqualTo(new[] { "den" }));
        }

        [Test]
        public void AKnownSkillArrivesAsADuplicateToSell()
        {
            var world = WorldOf(Config(), (P1, "mage"));
            world.TeachSkill(P1, "zap");

            var events = ClearTogether(world, P1);

            var reward = events.OfType<GateRewardGranted>().Single(e => e.Reward is ScrollDefinition);
            Assert.That(reward.IsDuplicate, Is.True);
            Assert.That(world.GetPlayer(P1).Duplicates.Select(d => d.Id), Has.Member("scroll-zap"));
        }

        [Test]
        public void ATableNamingAnUnknownClassOrScrollIsRefused()
        {
            var badClass = Config();
            badClass.Gates[0].ClassScrollIds["bard"] = "scroll-zap";
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(badClass));

            var badScroll = Config();
            badScroll.Gates[0].ClassScrollIds["mage"] = "scroll-nope";
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(badScroll));
        }
    }
}
