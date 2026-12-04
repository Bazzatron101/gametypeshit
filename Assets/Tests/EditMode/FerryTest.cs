using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ferries to the islands (ticket 125, ADR 0036): the party boards together with a ready check, arrives together, and only when the region is open.</summary>
    public class FerryTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);
        private static readonly Vec3 Port = new Vec3(-400f, 0f, 100f);
        private static readonly Vec3 Harbour = new Vec3(-600f, 0f, 90f);

        private static SimulationConfig Config(string region = null) => new SimulationConfig
        {
            TickRate = 60,
            Progression = new ProgressionDefinition { Ranks = ProgressionDefinition.GameRanks(), LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
            Hub = new HubDefinition { Centre = new Vec3(-80f, 0f, 0f), Width = 40f, Length = 30f },
            Overworld = new OverworldDefinition { LeakRadius = 10f },
            Ferries = new[] { new FerryDefinition { Id = "isles", Name = "Isles", PortName = "Port", HarbourName = "Harbour", Port = Port, Harbour = Harbour, OpenRegionId = region } },
        };

        private static SimulationWorld World(string region = null, int players = 2)
        {
            var world = new SimulationWorld(Config(region));
            for (var i = 1; i <= players; i++) world.AddPlayer(new PlayerId(i), Port + new Vec3(i * 0.5f, 0f, 0f));
            Step(world);
            return world;
        }

        private static List<SimulationEvent> Step(SimulationWorld world, PlayerAction action = default, PlayerId? who = null)
        {
            var commands = new Dictionary<PlayerId, PlayerCommand>();
            if (!action.IsNone) commands[who ?? A] = new PlayerCommand(0f, 0f, action: action);
            world.Step(commands);
            return world.Events.ToList();
        }

        private static float Distance(SimulationWorld world, PlayerId id, Vec3 to) => (world.GetPlayer(id).Position - to).Length;

        [Test]
        public void TheFerrySailsOnlyWhenTheWholePartyIsWaitingAtTheSameDock()
        {
            var world = World();
            Step(world, PlayerAction.Ferry("isles"), A);
            Assert.That(world.FerryWaitingFor(A), Is.EqualTo("isles"));
            Assert.That(Distance(world, A, Port), Is.LessThan(3f), "one waiting is not the party: it stays");

            var events = Step(world, PlayerAction.Ferry("isles"), B);
            Assert.That(events.OfType<FerryCrossed>().Single().ToHarbour, Is.True);
            Assert.That(Distance(world, A, Harbour), Is.LessThan(4f), "both arrive round the harbour");
            Assert.That(Distance(world, B, Harbour), Is.LessThan(4f));
            Assert.That(world.FerryWaitingFor(A), Is.Null, "nobody is waiting afterwards");
        }

        [Test]
        public void PressingAgainOrWalkingOffTheDockTakesTheMarkBack()
        {
            var world = World();
            Step(world, PlayerAction.Ferry("isles"), A);
            Step(world, PlayerAction.Ferry("isles"), A);
            Assert.That(world.FerryWaitingFor(A), Is.Null, "pressed again: stays ashore");

            Step(world, PlayerAction.Ferry("isles"), A);
            world.PlacePlayer(A, Port + new Vec3(50f, 0f, 0f));
            Step(world);
            Assert.That(world.FerryWaitingFor(A), Is.Null, "walked off");
        }

        [Test]
        public void SomeoneAwayFromTheDockHoldsTheFerryBack()
        {
            var world = World(players: 3);
            world.PlacePlayer(new PlayerId(3), Port + new Vec3(100f, 0f, 0f));
            Step(world);
            Step(world, PlayerAction.Ferry("isles"), A);
            Step(world, PlayerAction.Ferry("isles"), B);
            Assert.That(Distance(world, A, Port), Is.LessThan(3f), "the third hunter has not come");

            world.SetAway(new PlayerId(3), true); // dropped out: the ferry does not wait for them
            Step(world);
            Assert.That(Distance(world, A, Harbour), Is.LessThan(4f));
        }

        [Test]
        public void ItSailsBothWaysAndNotBeforeItsRegionIsOpen()
        {
            var world = World("riftlands");
            Step(world, PlayerAction.Ferry("isles"), A);
            Step(world, PlayerAction.Ferry("isles"), B);
            Assert.That(world.IsFerryOpen(world.Ferries[0]), Is.False);
            Assert.That(world.FerryWaitingFor(A), Is.Null, "not sailing: nobody can wait");
            Assert.That(Distance(world, A, Port), Is.LessThan(3f));

            world.SetOpenRegions(new[] { "riftlands" });
            Step(world, PlayerAction.Ferry("isles"), A);
            Step(world, PlayerAction.Ferry("isles"), B);
            Assert.That(Distance(world, A, Harbour), Is.LessThan(4f));

            Step(world, PlayerAction.Ferry("isles"), A); // and back from the harbour
            var back = Step(world, PlayerAction.Ferry("isles"), B);
            Assert.That(back.OfType<FerryCrossed>().Single().ToHarbour, Is.False);
            Assert.That(Distance(world, B, Port), Is.LessThan(4f));
        }

        [Test]
        public void WhoIsWaitingReachesAGuest()
        {
            var world = World();
            Step(world, PlayerAction.Ferry("isles"), A);
            var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(copy.FerryWaitingFor(A), Is.EqualTo("isles"));
            Assert.That(copy.FerryCounts("isles"), Is.EqualTo((1, 2)));
        }

        [Test]
        public void ABrokenFerryIsRefused()
        {
            var config = Config();
            config.Ferries = new[] { new FerryDefinition { Id = "x", Port = Port, Harbour = Port + new Vec3(1f, 0f, 0f) } };
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config), "two docks on top of each other");
        }
    }
}
