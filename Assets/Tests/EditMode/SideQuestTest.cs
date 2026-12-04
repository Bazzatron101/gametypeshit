using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Side quests (ticket 161, ADR 0035): offered, taken, run, rewarded once, saved with the world, shared with the party, solo, and skippable.</summary>
    public class SideQuestTest
    {
        private static readonly PlayerId Host = new PlayerId(1);
        private static readonly PlayerId Guest = new PlayerId(2);
        private static readonly Vec3 HubCentre = new Vec3(-80f, 0f, 0f);
        private static readonly Vec3 Giver = HubCentre + new Vec3(4f, 0f, 4f);

        private static SideQuestDefinition Quest(bool solo = false, bool errand = false) => new SideQuestDefinition
        {
            Id = "leak", Name = "The leak", Rank = "E", Giver = "Villager", GiverPosition = Giver, AfterGateId = "warren", GateId = "leak-gate",
            Solo = solo, RewardGold = 100,
            ErrandMaterialId = errand ? "iron" : null, ErrandCount = errand ? 2 : 0,
        };

        private static SimulationConfig Config(SideQuestDefinition quest)
        {
            RoomDefinition Room() => new RoomDefinition { Width = 10f, Length = 10f };
            GateDefinition G(string id) => new GateDefinition { Id = id, Name = id, Rank = "E", Rooms = { Room() } };
            return new SimulationConfig
            {
                TickRate = 60,
                Progression = new ProgressionDefinition { Ranks = ProgressionDefinition.GameRanks(), LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
                Hub = new HubDefinition { Centre = HubCentre, Width = 40f, Length = 30f, ReturnCountdownSeconds = 1f },
                Gates = new[] { G("warren"), G("leak-gate"), G("other") },
                Materials = new[] { new MaterialDefinition { Id = "iron", Name = "Iron", Tier = "E", SellValue = 1 } },
                SideQuests = quest == null ? new SideQuestDefinition[0] : new[] { quest },
            };
        }

        private static SimulationWorld World(SideQuestDefinition quest, int players = 1)
        {
            var world = new SimulationWorld(Config(quest));
            for (var i = 1; i <= players; i++) world.AddPlayer(new PlayerId(i), Giver);
            Step(world);
            return world;
        }

        private static List<SimulationEvent> Step(SimulationWorld world, PlayerAction action = default, PlayerId? who = null, int ticks = 1)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                var commands = new Dictionary<PlayerId, PlayerCommand>();
                if (i == 0 && !action.IsNone) commands[who ?? Host] = new PlayerCommand(0f, 0f, action: action);
                world.Step(commands);
                all.AddRange(world.Events);
            }
            return all;
        }

        private static void RunGate(SimulationWorld world, string gateId)
        {
            world.StartGate(gateId);
            Step(world, ticks: 400);
        }

        [Test]
        public void ItIsOfferedOnlyOnceItsGateIsClearedAndTakenAtItsGiver()
        {
            var world = World(Quest());
            Assert.That(world.IsSideQuestOffered("leak"), Is.False, "the warren is not cleared yet");
            Step(world, PlayerAction.SideQuest("leak"));
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(0), "not offered, so not taken");

            world.SetClearedGates(new[] { "warren" });
            Assert.That(world.IsSideQuestOffered("leak"));
            world.PlacePlayer(Host, HubCentre + new Vec3(-10f, 0f, -10f));
            Step(world);
            Step(world, PlayerAction.SideQuest("leak"));
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(0), "too far from the giver");

            world.PlacePlayer(Host, Giver);
            Step(world);
            var events = Step(world, PlayerAction.SideQuest("leak"));
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(SimulationWorld.SideQuestTaken));
            Assert.That(events.OfType<SideQuestChanged>().Single().State, Is.EqualTo(1));
        }

        [Test]
        public void RunningItsGateFinishesItAndPaysOnce()
        {
            var world = World(Quest());
            world.SetClearedGates(new[] { "warren" });
            Step(world, PlayerAction.SideQuest("leak"));
            var gold = world.GetPlayer(Host).Gold;

            RunGate(world, "leak-gate");

            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(SimulationWorld.SideQuestDone));
            Assert.That(world.GetPlayer(Host).Gold, Is.EqualTo(gold + 100));
            Assert.That(world.SideQuestsDone, Is.EqualTo(new[] { "leak" }));

            Step(world, ticks: 200); // home
            RunGate(world, "leak-gate"); // again
            Assert.That(world.GetPlayer(Host).Gold, Is.EqualTo(gold + 100), "the reward once");
        }

        [Test]
        public void ARunOfTheGateWithoutTakingItDoesNotFinishIt()
        {
            var world = World(Quest());
            world.SetClearedGates(new[] { "warren" });
            RunGate(world, "leak-gate");
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(0));
        }

        [Test]
        public void AnErrandAfterTheRunIsHandedInAtTheGiver()
        {
            var world = World(Quest(errand: true));
            world.SetClearedGates(new[] { "warren" });
            world.GrantMaterial(Host, "iron", 3);
            Step(world, PlayerAction.SideQuest("leak"));
            RunGate(world, "leak-gate");
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(SimulationWorld.SideQuestGateRunDone), "the run is done, the errand is left");

            Step(world, ticks: 200);
            world.PlacePlayer(Host, Giver);
            Step(world);
            Step(world, PlayerAction.SideQuest("leak"));
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(SimulationWorld.SideQuestDone));
            Assert.That(world.GetPlayer(Host).Materials["iron"], Is.EqualTo(1), "two were handed in");
        }

        [Test]
        public void AnErrandWithTooLittleIsNotHandedIn()
        {
            var world = World(Quest(errand: true));
            world.SetClearedGates(new[] { "warren" });
            world.GrantMaterial(Host, "iron", 1);
            Step(world, PlayerAction.SideQuest("leak"));
            RunGate(world, "leak-gate");
            Step(world, ticks: 200);
            world.PlacePlayer(Host, Giver);
            Step(world);
            Step(world, PlayerAction.SideQuest("leak"));
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(SimulationWorld.SideQuestGateRunDone));
            Assert.That(world.GetPlayer(Host).Materials["iron"], Is.EqualTo(1));
        }

        [Test]
        public void AGuestsPartCountsForTheHostsWorldAndEveryoneThereIsPaid()
        {
            var world = World(Quest(), players: 2);
            world.SetClearedGates(new[] { "warren" });
            Step(world, PlayerAction.SideQuest("leak"), Guest); // the guest takes it
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(1));
            RunGate(world, "leak-gate");
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(SimulationWorld.SideQuestDone));
            Assert.That(world.GetPlayer(Host).Gold, Is.EqualTo(100));
            Assert.That(world.GetPlayer(Guest).Gold, Is.EqualTo(100));
        }

        [Test]
        public void ASoloRunTakesOnlyTheHostAndBringsTheOthersBack()
        {
            var world = World(Quest(solo: true), players: 2);
            world.SetClearedGates(new[] { "warren" });
            Step(world, PlayerAction.SideQuest("leak"));
            world.StartGate("leak-gate");
            Step(world, ticks: 5);
            Assert.That(world.GetPlayer(Guest).IsAway, Is.True, "the guest stays behind");
            Assert.That(world.GetPlayer(Host).IsAway, Is.False);

            Step(world, ticks: 400);
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(SimulationWorld.SideQuestDone));
            Assert.That(world.GetPlayer(Host).Gold, Is.EqualTo(100));
            Assert.That(world.GetPlayer(Guest).Gold, Is.EqualTo(0), "not there, not paid");
            Step(world, ticks: 300);
            Assert.That(world.HasGate, Is.False);
            Assert.That(world.GetPlayer(Guest).IsAway, Is.False, "back with the party");
        }

        [Test]
        public void ANormalQuestKeepsTheGuestsIn()
        {
            var world = World(Quest(solo: false), players: 2);
            world.SetClearedGates(new[] { "warren" });
            Step(world, PlayerAction.SideQuest("leak"));
            world.StartGate("leak-gate");
            Step(world, ticks: 5);
            Assert.That(world.GetPlayer(Guest).IsAway, Is.False);
        }

        [Test]
        public void TheWorldsQuestsSurviveASnapshotAndTheHostsSave()
        {
            var world = World(Quest());
            world.SetClearedGates(new[] { "warren" });
            Step(world, PlayerAction.SideQuest("leak"));
            RunGate(world, "leak-gate");

            var copy = SimulationWorld.FromSnapshot(Config(Quest()), world.CaptureSnapshot());
            Assert.That(copy.SideQuestStateOf("leak"), Is.EqualTo(SimulationWorld.SideQuestDone), "guests see it");

            var loaded = new SimulationWorld(Config(Quest()));
            loaded.SetSideQuests(world.SideQuests); // what the host's save gives back
            Assert.That(loaded.SideQuestsDone, Is.EqualTo(new[] { "leak" }));
            Assert.That(new SimulationWorld(Config(Quest())).SideQuestsDone, Is.Empty, "an older world has none done");
        }

        [Test]
        public void SkippingTheQuestBlocksNothing()
        {
            var world = World(Quest());
            world.SetClearedGates(new[] { "warren" });
            RunGate(world, "other");
            Assert.That(world.ClearedGates, Has.Member("other"));
            Assert.That(world.IsSideQuestOffered("leak"), Is.True, "still there if they come back to it");
        }

        [Test]
        public void ABrokenQuestIsRefusedWhenTheWorldIsMade()
        {
            var noGate = Quest(); noGate.GateId = "nowhere";
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(Config(noGate)));
            var nobody = Quest(); nobody.GiverPosition = null;
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(Config(nobody)));
            var nothing = Quest(); nothing.GateId = null;
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(Config(nothing)));
        }

        [Test]
        public void TheHostsWorldFileKeepsTheQuestsAndAnOlderOneHasNoneDone()
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hs-sidequest-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var saves = new HunterSystem.Game.WorldSaves(root);
                var record = saves.LoadOrNew();
                Assert.That(record.SideQuests, Is.Empty, "a new world has none");
                record.SideQuests["leak"] = SimulationWorld.SideQuestDone;
                record.SideQuests["other"] = SimulationWorld.SideQuestTaken;
                saves.Save(record);
                var loaded = new HunterSystem.Game.WorldSaves(root).LoadOrNew();
                Assert.That(loaded.SideQuests, Is.EquivalentTo(new Dictionary<string, int> { ["leak"] = 3, ["other"] = 1 }));
            }
            finally { if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true); }
        }

        // --- Ticket 162: the village that was helped changes ------------------------------------------------

        private static SimulationWorld VillageWorld(out PlaceSite village)
        {
            var quest = Quest();
            quest.GiverPosition = null;
            quest.GiverNearGateId = "leak-gate";
            quest.RewardTownPoints = 6;
            var config = Config(quest);
            var overworld = new OverworldDefinition { LeakRadius = 10f, TownRadius = 20f };
            overworld.Gates.Add(new GateSite { GateId = "leak-gate", Entrance = new Vec3(300f, 0f, 0f), Region = "g", KnownFromStart = false });
            overworld.Gates.Add(new GateSite { GateId = "warren", Entrance = new Vec3(0f, 0f, 300f), Region = "g", KnownFromStart = true });
            village = new PlaceSite { Id = "bramble", Name = "Bramble", Kind = PlaceKind.Village, Position = new Vec3(280f, 0f, 20f), Radius = 15f, Region = "g" };
            overworld.Places.Add(village);
            overworld.Places.Add(new PlaceSite { Id = "far", Name = "Far", Kind = PlaceKind.Village, Position = new Vec3(0f, 0f, 250f), Radius = 15f, Region = "h" });
            config.Overworld = overworld;
            var world = new SimulationWorld(config);
            world.AddPlayer(Host, new Vec3(283f, 0f, 23f));
            Step(world);
            return world;
        }

        [Test]
        public void TheGiverStandsInTheVillageNearestTheLeakAndMovesOnceHelped()
        {
            var world = VillageWorld(out var village);
            var quest = world.SideQuestById("leak");
            var before = world.SideQuestGiverPosition(quest).Value;
            Assert.That((before - village.Position).Length, Is.LessThan(6f), "in the village nearest the leak, not the far one");

            world.SetClearedGates(new[] { "warren" });
            Step(world, PlayerAction.SideQuest("leak"));
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(1));
            Assert.That(world.IsGateFound("leak-gate"), Is.True, "told where the hidden gate is");
            Assert.That(world.TownDevelopment.ContainsKey("bramble"), Is.False, "nothing changed yet");

            RunGate(world, "leak-gate");
            Step(world, ticks: 200);

            var after = world.SideQuestGiverPosition(quest).Value;
            Assert.That((after - before).Length, Is.GreaterThan(3f), "the person stands somewhere new");
            Assert.That(world.TownDevelopment["bramble"], Is.GreaterThanOrEqualTo(6), "the village that was helped grew");
            Assert.That(world.TownDevelopment.ContainsKey("far"), Is.False, "and no other");
        }

        [Test]
        public void AVillageNotHelpedStaysAsItWasAndTheChangeReachesAGuest()
        {
            var world = VillageWorld(out var village);
            world.SetClearedGates(new[] { "warren" });
            RunGate(world, "leak-gate"); // run, but never took the quest
            Step(world, ticks: 200);
            Assert.That(world.SideQuestStateOf("leak"), Is.EqualTo(0));
            Assert.That(world.TownDevelopment.GetValueOrDefault("bramble"), Is.LessThan(6), "not helped by the quest");
        }
    }
}
