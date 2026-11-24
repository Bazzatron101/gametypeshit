using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Scrolls (ticket 113): the only way to learn a skill. Locked to classes and specialties.</summary>
    public class ScrollTest
    {
        private static readonly PlayerId P1 = new PlayerId(1), P2 = new PlayerId(2);

        private static SkillDefinition Skill(string id, string classId = null, string specialtyId = null) => new SkillDefinition
        {
            Id = id, Name = id, Effect = SkillEffectKind.Area, Damage = 5, Radius = 2f, ClassId = classId, SpecialtyId = specialtyId,
        };

        private static ClassDefinition Class(string id) => new ClassDefinition { Id = id, Name = id };

        private static ClassDefinition MageWithStorm() =>
            new ClassDefinition { Id = "mage", Name = "mage", Specialties = { new SpecialtyDefinition { Id = "storm", Name = "Storm", ClassId = "mage", Rank = "D" } } };

        private static ScrollDefinition Scroll(string skill, string[] classes = null, string[] specialties = null) => new ScrollDefinition
        {
            Id = "scroll-" + skill, Name = "Scroll of " + skill, SkillId = skill, SellValue = 40,
            ClassIds = classes ?? new string[0], SpecialtyIds = specialties ?? new string[0],
        };

        private static SimulationConfig Config(params ScrollDefinition[] scrolls) => new SimulationConfig
        {
            TickRate = 60,
            LightAttack = new AttackDefinition { Damage = 10, Range = 2f, ArcDegrees = 120f, CooldownSeconds = 0.4f },
            Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
            StatEffects = new StatEffectsDefinition(),
            Classes = new[] { MageWithStorm(), Class("brute") },
            Skills = new[] { Skill("zap", "mage"), Skill("smash", "brute"), Skill("shared"), Skill("nova", "mage", "storm") },
            Scrolls = scrolls,
        };

        private static SimulationWorld World(SimulationConfig config, string classId = "mage")
        {
            var sim = new SimulationWorld(config);
            sim.AddPlayer(P1, Vec3.Zero, new CharacterRecord { ClassId = classId, Level = 1 });
            return sim;
        }

        private static List<SimulationEvent> Step(SimulationWorld sim, Dictionary<PlayerId, PlayerCommand> commands = null)
        {
            sim.Step(commands ?? new Dictionary<PlayerId, PlayerCommand>());
            return sim.Events.ToList();
        }

        private static Dictionary<PlayerId, PlayerCommand> Text(PlayerId who, string text) =>
            new Dictionary<PlayerId, PlayerCommand> { [who] = new PlayerCommand(0f, 0f, sellItemId: text) };

        [Test]
        public void ANewCharacterKnowsNoSkills()
        {
            var sim = World(Config(Scroll("zap", new[] { "mage" })));

            Assert.That(sim.GetPlayer(P1).KnownSkills, Is.Empty);
            Assert.That(sim.GetPlayer(P1).SkillSlots.Select(s => s.Skill), Has.All.Null);
        }

        [Test]
        public void ReadingAScrollLearnsTheSkillIntoTheFirstSlotAndUsesTheScrollUp()
        {
            var sim = World(Config(Scroll("zap", new[] { "mage" })));
            sim.GiveScroll(P1, "scroll-zap");
            Step(sim);

            var events = Step(sim, Text(P1, SimulationWorld.ReadScrollCommand("scroll-zap")));

            Assert.That(events.OfType<SkillUnlocked>().Single().Skill.Id, Is.EqualTo("zap"));
            Assert.That(sim.GetPlayer(P1).KnownSkills.Select(s => s.Id), Is.EqualTo(new[] { "zap" }));
            Assert.That(sim.GetPlayer(P1).SkillSlots[0].Skill.Id, Is.EqualTo("zap"));
            Assert.That(sim.GetPlayer(P1).Scrolls, Is.Empty);
        }

        [Test]
        public void AScrollLockedToAnotherClassCannotBeRead()
        {
            var sim = World(Config(Scroll("smash", new[] { "brute" })));
            sim.GiveScroll(P1, "scroll-smash");
            Step(sim);

            Assert.That(sim.CanRead(P1, sim.ScrollById("scroll-smash")), Is.False);
            Step(sim, Text(P1, SimulationWorld.ReadScrollCommand("scroll-smash")));

            Assert.That(sim.GetPlayer(P1).KnownSkills, Is.Empty);
            Assert.That(sim.GetPlayer(P1).Scrolls.Count, Is.EqualTo(1), "it stays in the bag");
        }

        [Test]
        public void AScrollForASkillAlreadyKnownCannotBeRead()
        {
            var sim = World(Config(Scroll("zap", new[] { "mage" })));
            sim.TeachSkill(P1, "zap");
            sim.GiveScroll(P1, "scroll-zap");
            Step(sim);

            Assert.That(sim.CanRead(P1, sim.ScrollById("scroll-zap")), Is.False);
            Step(sim, Text(P1, SimulationWorld.ReadScrollCommand("scroll-zap")));

            Assert.That(sim.GetPlayer(P1).Scrolls.Count, Is.EqualTo(1));
        }

        [Test]
        public void AScrollWithNoLocksCanBeReadByAnyClass()
        {
            var sim = World(Config(Scroll("shared")), "brute");

            Assert.That(sim.CanRead(P1, sim.ScrollById("scroll-shared")), Is.True);
        }

        [Test]
        public void ASpecialtyLockedScrollIsReadByThatSpecialtyOnly()
        {
            var config = Config(Scroll("nova", specialties: new[] { "storm" }));
            var sim = World(config);
            sim.GiveScroll(P1, "scroll-nova");
            Step(sim);
            Assert.That(sim.CanRead(P1, sim.ScrollById("scroll-nova")), Is.False, "a mage without the specialty cannot read it");

            var record = sim.CaptureCharacter(P1);
            record.Specialties.Add("storm");
            var withIt = new SimulationWorld(config);
            withIt.AddPlayer(P1, Vec3.Zero, record);

            Assert.That(withIt.CanRead(P1, withIt.ScrollById("scroll-nova")), Is.True);
        }

        [Test]
        public void AScrollCanBeGivenToAPartyMemberWhoCanReadIt()
        {
            var sim = World(Config(Scroll("zap", new[] { "mage" })));
            sim.AddPlayer(P2, Vec3.Zero, new CharacterRecord { ClassId = "mage", Level = 1 });
            sim.GiveScroll(P1, "scroll-zap");
            Step(sim);

            Step(sim, Text(P1, SimulationWorld.GiveScrollCommand(P2, "scroll-zap")));

            Assert.That(sim.GetPlayer(P1).Scrolls, Is.Empty);
            Assert.That(sim.GetPlayer(P2).Scrolls.Select(s => s.Id), Is.EqualTo(new[] { "scroll-zap" }));
        }

        [Test]
        public void AScrollIsNotGivenToSomeoneWhoCannotReadItOrIsNotThere()
        {
            var sim = World(Config(Scroll("zap", new[] { "mage" })));
            sim.AddPlayer(P2, Vec3.Zero, new CharacterRecord { ClassId = "brute", Level = 1 });
            sim.GiveScroll(P1, "scroll-zap");
            Step(sim);

            Step(sim, Text(P1, SimulationWorld.GiveScrollCommand(P2, "scroll-zap")));
            Step(sim, Text(P1, SimulationWorld.GiveScrollCommand(new PlayerId(9), "scroll-zap")));
            Step(sim, Text(P2, SimulationWorld.GiveScrollCommand(P1, "scroll-zap"))); // not theirs to give

            Assert.That(sim.GetPlayer(P1).Scrolls.Count, Is.EqualTo(1));
            Assert.That(sim.GetPlayer(P2).Scrolls, Is.Empty);
        }

        [Test]
        public void HeldScrollsAndKnownSkillsSurviveASave()
        {
            var config = Config(Scroll("zap", new[] { "mage" }), Scroll("shared"));
            var sim = World(config);
            sim.GiveScroll(P1, "scroll-zap");
            sim.GiveScroll(P1, "scroll-shared");
            Step(sim);
            Step(sim, Text(P1, SimulationWorld.ReadScrollCommand("scroll-shared")));

            var saved = CharacterCodec.Decode(CharacterCodec.Encode(sim.CaptureCharacter(P1)));
            var again = new SimulationWorld(config);
            again.AddPlayer(P1, Vec3.Zero, saved);

            Assert.That(again.GetPlayer(P1).KnownSkills.Select(s => s.Id), Is.EqualTo(new[] { "shared" }));
            Assert.That(again.GetPlayer(P1).Scrolls.Select(s => s.Id), Is.EqualTo(new[] { "scroll-zap" }));
        }

        [Test]
        public void AnOldSaveKeepsEverySkillItKnew()
        {
            var config = Config(Scroll("zap", new[] { "mage" }));
            var old = new CharacterRecord { ClassId = "mage", Level = 5 };
            old.KnownSkills.AddRange(new[] { "zap", "shared" });
            old.SkillBar[0] = "zap";
            old.SkillBar[1] = "shared";
            var sim = new SimulationWorld(config);

            sim.AddPlayer(P1, Vec3.Zero, CharacterCodec.Decode(CharacterCodec.Encode(old, 13)));

            Assert.That(sim.GetPlayer(P1).KnownSkills.Select(s => s.Id), Is.EqualTo(new[] { "zap", "shared" }));
            Assert.That(sim.GetPlayer(P1).SkillSlots.Select(s => s.Skill?.Id).Take(2), Is.EqualTo(new[] { "zap", "shared" }));
        }

        [Test]
        public void AScrollSurvivesASnapshot()
        {
            var config = Config(Scroll("zap", new[] { "mage" }));
            var sim = World(config);
            sim.GiveScroll(P1, "scroll-zap");
            Step(sim);

            var copy = SimulationWorld.FromSnapshot(config, sim.CaptureSnapshot());

            Assert.That(copy.GetPlayer(P1).Scrolls.Select(s => s.Id), Is.EqualTo(new[] { "scroll-zap" }));
        }

        [Test]
        public void AScrollNamingAnUnknownSkillClassOrSpecialtyIsRefused()
        {
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(Config(Scroll("missing"))));
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(Config(Scroll("zap", new[] { "nobody" }))));
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(Config(Scroll("zap", specialties: new[] { "nothing" }))));
        }
    }
}
