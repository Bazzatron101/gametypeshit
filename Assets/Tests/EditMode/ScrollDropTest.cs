using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Scrolls in a gate's drop list (ticket 114): a chance per player per clear, from the gate's fixed list.</summary>
    public class ScrollDropTest
    {
        private static readonly PlayerId P1 = new PlayerId(1);
        private static readonly Vec3 HubCentre = new Vec3(0f, 0f, -60f);

        private static SkillDefinition Skill(string id, string classId = null) => new SkillDefinition
        {
            Id = id, Name = id, Effect = SkillEffectKind.Area, Damage = 5, Radius = 2f, ClassId = classId,
        };

        private static ScrollDefinition Scroll(string skill, Rarity rarity = Rarity.Common, params string[] classes) => new ScrollDefinition
        {
            Id = "scroll-" + skill, Name = "Scroll of " + skill, SkillId = skill, SellValue = 40, Rarity = rarity, ClassIds = classes,
        };

        private static readonly ScrollDefinition Common = Scroll("a", Rarity.Common, "mage");
        private static readonly ScrollDefinition Rare = Scroll("b", Rarity.Rare);
        private static readonly ScrollDefinition Other = Scroll("c", Rarity.Common, "brute");

        private static SimulationConfig Config(int chance, params ScrollDefinition[] pool)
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
            foreach (var scroll in pool) gate.RewardPool.Add(scroll);
            return new SimulationConfig
            {
                TickRate = 60,
                PlayerMaxHealth = 1000,
                Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
                Hub = new HubDefinition { Centre = HubCentre, Width = 30f, Length = 20f },
                Classes = new[] { new ClassDefinition { Id = "mage", Name = "mage" }, new ClassDefinition { Id = "brute", Name = "brute" } },
                Skills = new[] { Skill("a", "mage"), Skill("b"), Skill("c", "brute") },
                Scrolls = new[] { Common, Rare, Other },
                Gates = new[] { gate },
                ScrollChancePercent = chance,
            };
        }

        /// <summary>Clears the gate once after <paramref name="wait"/> idle ticks (so each clear has its own roll) and returns the scroll rewards.</summary>
        private static List<GateRewardGranted> Clear(SimulationConfig config, int wait, string classId = "mage")
        {
            var world = new SimulationWorld(config);
            world.AddPlayer(P1, HubCentre, new CharacterRecord { ClassId = classId, Level = 1 });
            var none = new Dictionary<PlayerId, PlayerCommand>();
            for (var i = 0; i < wait + 1; i++) world.Step(none);
            world.StartGate("den");
            world.PlacePlayer(P1, new Vec3(0f, 0f, 10f));
            world.Step(none);
            world.DamageEnemy(world.EnemyIds.Single(), P1, 100);
            world.Step(none);
            return world.Events.OfType<GateRewardGranted>().Where(e => e.Reward is ScrollDefinition).ToList();
        }

        [Test]
        public void AboutOneClearInThreeDropsAScrollFromTheGatesOwnList()
        {
            var config = Config(33, Common, Rare);

            var drops = Enumerable.Range(0, 600).SelectMany(i => Clear(config, i)).ToList();

            Assert.That(drops.Count, Is.InRange(150, 250), "about 33% of 600 clears");
            Assert.That(drops.Select(d => d.Reward.Id).Distinct(), Is.SubsetOf(new[] { Common.Id, Rare.Id }), "only the gate's list, never the other class's scroll");
            Assert.That(drops.Count(d => d.Reward == Common), Is.GreaterThan(drops.Count(d => d.Reward == Rare)), "the Rare one comes up less");
        }

        [Test]
        public void NoChanceMeansNoScrolls()
        {
            var config = Config(0, Common, Rare);

            Assert.That(Enumerable.Range(0, 100).SelectMany(i => Clear(config, i)), Is.Empty);
        }

        [Test]
        public void AGateWithNoScrollsDropsNone()
        {
            var config = Config(100);

            Assert.That(Enumerable.Range(0, 20).SelectMany(i => Clear(config, i)), Is.Empty);
        }

        [Test]
        public void TheDrawIsTheSameOnEveryMachine()
        {
            var config = Config(50, Common, Rare, Other);

            var first = Enumerable.Range(0, 80).Select(i => string.Join(",", Clear(config, i).Select(d => d.Reward.Id + d.IsDuplicate))).ToList();
            var replay = Enumerable.Range(0, 80).Select(i => string.Join(",", Clear(config, i).Select(d => d.Reward.Id + d.IsDuplicate))).ToList();

            Assert.That(replay, Is.EqualTo(first));
        }

        [Test]
        public void AScrollForAClassNobodyPlaysCanDropAndIsADuplicateToSell()
        {
            var config = Config(100, Other); // only the brute's scroll, for a mage

            var drops = Enumerable.Range(0, 5).SelectMany(i => Clear(config, i)).ToList();

            Assert.That(drops, Is.Not.Empty);
            Assert.That(drops.All(d => d.Reward == Other && d.IsDuplicate), Is.True);
        }

        [Test]
        public void AReadableScrollGoesToTheHunterAndAKnownOneIsADuplicate()
        {
            var config = Config(100, Common);
            var world = new SimulationWorld(config);
            world.AddPlayer(P1, HubCentre, new CharacterRecord { ClassId = "mage", Level = 1 });
            var none = new Dictionary<PlayerId, PlayerCommand>();
            world.Step(none);
            world.StartGate("den");
            world.PlacePlayer(P1, new Vec3(0f, 0f, 10f));
            world.Step(none);
            world.DamageEnemy(world.EnemyIds.Single(), P1, 100);
            world.Step(none);

            var drop = world.Events.OfType<GateRewardGranted>().Single(e => e.Reward is ScrollDefinition);
            Assert.That(drop.IsDuplicate, Is.False);
            Assert.That(world.GetPlayer(P1).Scrolls.Select(s => s.Id), Is.EqualTo(new[] { Common.Id }));
        }
    }
}
