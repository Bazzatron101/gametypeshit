using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Scroll fusion at the scribe (ticket 132): hidden pairs found by trying; a wrong try costs the catalyst only.</summary>
    public class FusionTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 HubCentre = new Vec3(0f, 0f, -60f);
        private static readonly Vec3 ScribeAt = HubCentre + new Vec3(-6f, 0f, 0f);

        private static SkillDefinition Skill(string id) => new SkillDefinition { Id = id, Name = id, ClassId = "mage", Effect = SkillEffectKind.Area, Radius = 2f };

        private static ScrollDefinition Scroll(string skill, params string[] classes) => new ScrollDefinition
        {
            Id = "scroll-" + skill, Name = "Scroll of " + skill, SkillId = skill, SellValue = 40, ClassIds = classes,
        };

        private static SimulationConfig Config() => new SimulationConfig
        {
            TickRate = 60,
            Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
            Hub = new HubDefinition { Centre = HubCentre, Width = 30f, Length = 20f },
            Classes = new[] { new ClassDefinition { Id = "mage", Name = "mage" } },
            Skills = new[] { Skill("fire"), Skill("ice"), Skill("wind"), Skill("steam") },
            Scrolls = new[] { Scroll("fire", "mage"), Scroll("ice", "mage"), Scroll("wind", "mage"), Scroll("steam", "mage") },
            Materials = new[] { new MaterialDefinition { Id = "iron", Name = "Iron", Tier = "E", SellValue = 5 }, new MaterialDefinition { Id = "steel", Name = "Steel", Tier = "C", SellValue = 5 } },
            Fusions = new[] { new FusionDefinition { Id = "steam-fusion", ScrollAId = "scroll-fire", ScrollBId = "scroll-ice", CatalystId = "iron", ResultScrollId = "scroll-steam" } },
            Scribes = new[] { new ScribeDefinition { Id = "scribe", Name = "Scribe", Position = ScribeAt, Radius = 2f } },
        };

        private static SimulationWorld World(Vec3? at = null, params string[] scrolls)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, at ?? ScribeAt, new CharacterRecord { ClassId = "mage", Level = 1 });
            foreach (var id in scrolls) world.GiveScroll(P, id);
            world.GrantMaterial(P, "iron", 2);
            world.GrantMaterial(P, "steel", 1);
            Step(world);
            return world;
        }

        private static List<SimulationEvent> Step(SimulationWorld world, string text = null)
        {
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = text == null ? PlayerCommand.None : new PlayerCommand(0f, 0f, sellItemId: text) });
            return world.Events.ToList();
        }

        [Test]
        public void AListedPairWithItsCatalystFusesAndIsRecorded()
        {
            var world = World(null, "scroll-fire", "scroll-ice");

            var events = Step(world, SimulationWorld.FuseCommand("scroll-fire", "scroll-ice", "iron"));

            Assert.That(events.OfType<FusionAttempted>().Single().ResultScrollId, Is.EqualTo("scroll-steam"));
            var state = world.GetPlayer(P);
            Assert.That(state.Scrolls.Select(s => s.Id), Is.EqualTo(new[] { "scroll-steam" }), "both scrolls used, the result given");
            Assert.That(state.Materials["iron"], Is.EqualTo(1), "one catalyst used");
            Assert.That(state.FoundFusions, Is.EqualTo(new[] { "steam-fusion" }));
        }

        [Test]
        public void TheOrderOfTheTwoScrollsDoesNotMatter()
        {
            var world = World(null, "scroll-fire", "scroll-ice");

            Step(world, SimulationWorld.FuseCommand("scroll-ice", "scroll-fire", "iron"));

            Assert.That(world.GetPlayer(P).Scrolls.Select(s => s.Id), Is.EqualTo(new[] { "scroll-steam" }));
        }

        [Test]
        public void AnUnlistedTryLosesTheCatalystAndKeepsTheScrolls()
        {
            var world = World(null, "scroll-fire", "scroll-wind");

            var events = Step(world, SimulationWorld.FuseCommand("scroll-fire", "scroll-wind", "iron"));

            Assert.That(events.OfType<FusionAttempted>().Single().Success, Is.False);
            var state = world.GetPlayer(P);
            Assert.That(state.Scrolls.Count, Is.EqualTo(2), "the scrolls are kept");
            Assert.That(state.Materials["iron"], Is.EqualTo(1), "the catalyst is lost");
            Assert.That(state.FoundFusions, Is.Empty);
        }

        [Test]
        public void TheRightPairWithTheWrongCatalystIsAMiss()
        {
            var world = World(null, "scroll-fire", "scroll-ice");

            Step(world, SimulationWorld.FuseCommand("scroll-fire", "scroll-ice", "steel"));

            var state = world.GetPlayer(P);
            Assert.That(state.Scrolls.Count, Is.EqualTo(2));
            Assert.That(state.Materials.ContainsKey("steel"), Is.False, "the steel is lost");
            Assert.That(state.FoundFusions, Is.Empty);
        }

        [Test]
        public void NothingHappensWithoutTheItemsOrAwayFromTheScribe()
        {
            var missing = World(null, "scroll-fire"); // one scroll only
            Step(missing, SimulationWorld.FuseCommand("scroll-fire", "scroll-ice", "iron"));
            Assert.That(missing.GetPlayer(P).Materials["iron"], Is.EqualTo(2), "nothing spent");

            var away = World(HubCentre + new Vec3(6f, 0f, 0f), "scroll-fire", "scroll-ice");
            Step(away, SimulationWorld.FuseCommand("scroll-fire", "scroll-ice", "iron"));
            Assert.That(away.GetPlayer(P).Scrolls.Count, Is.EqualTo(2));
            Assert.That(away.GetPlayer(P).Materials["iron"], Is.EqualTo(2));

            var same = World(null, "scroll-fire"); // the same scroll twice needs two copies
            Step(same, SimulationWorld.FuseCommand("scroll-fire", "scroll-fire", "iron"));
            Assert.That(same.GetPlayer(P).Materials["iron"], Is.EqualTo(2));
        }

        [Test]
        public void FoundFusionsAreSavedAndSurviveASnapshot()
        {
            var world = World(null, "scroll-fire", "scroll-ice");
            Step(world, SimulationWorld.FuseCommand("scroll-fire", "scroll-ice", "iron"));

            var saved = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            Assert.That(saved.FoundFusions, Is.EqualTo(new[] { "steam-fusion" }));

            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(copy.GetPlayer(P).FoundFusions, Is.EqualTo(new[] { "steam-fusion" }));
        }

        [Test]
        public void ABadFusionIsRefused()
        {
            var config = Config();
            config.Fusions = new[] { new FusionDefinition { Id = "x", ScrollAId = "scroll-fire", ScrollBId = "scroll-nope", CatalystId = "iron", ResultScrollId = "scroll-steam" } };
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config));

            config = Config();
            config.Fusions = new[] { new FusionDefinition { Id = "x", ScrollAId = "scroll-fire", ScrollBId = "scroll-ice", CatalystId = "mud", ResultScrollId = "scroll-steam" } };
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
