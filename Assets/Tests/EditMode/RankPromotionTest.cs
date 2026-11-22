using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Rank promotions (tickets 25 and 109). The host's world is promoted only by clearing the gate that carries a rank-up quest,
    /// through that quest: never by reaching a level. The promotion opens the rank's regions, licenses its gates, and its
    /// promotion scene plays once the party is home. A character has no rank of its own: it uses the world's.
    /// </summary>
    public class RankPromotionTest
    {
        private static readonly PlayerId Host = new PlayerId(1);
        private static readonly PlayerId Guest = new PlayerId(2);

        private static readonly Vec3 Town = new Vec3(-80f, 0f, 0f);

        /// <summary>A one-room gate with nothing in it: it is cleared the moment the party is in. With a quest when asked.</summary>
        private static GateDefinition QuestGate(string id, string rank, bool quest = true) => new GateDefinition
        {
            Id = id, Name = id, Rank = rank,
            RankUpQuest = quest ? new RankUpQuestDefinition { BossHealthPercent = 150, BossDamagePercent = 125 } : null,
            Rooms = { new RoomDefinition { Width = 10f, Length = 10f } },
        };

        private static readonly EnemyDefinition Warlord = new EnemyDefinition
        {
            Name = "Warlord", MaxHealth = 1000, MoveSpeed = 0f, XpReward = 0,
            Boss = new BossDefinition { Attacks = { new BossAttackDefinition { Kind = BossAttackKind.Slam, Damage = 10, WindupSeconds = 0.5f, CooldownSeconds = 1f, Radius = 3f } } },
        };

        private static GateDefinition BossQuestGate()
        {
            var gate = QuestGate("keep", "E");
            gate.Rooms[0].Spawns.Add(new RoomSpawn(Warlord, Vec3.Zero));
            return gate;
        }

        /// <summary>Small bands, so a test could show they are not what promotes: D at 3, C at 5, B at 7.</summary>
        private static RankDefinition[] Ranks() => new[]
        {
            new RankDefinition { Id = "E", FirstLevel = 1 },
            new RankDefinition { Id = "D", FirstLevel = 3, OpensRegions = new[] { "marsh" }, GrantsMount = true },
            new RankDefinition { Id = "C", FirstLevel = 5 },
            new RankDefinition { Id = "B", FirstLevel = 7, OpensRegions = new[] { "steppe" } },
        };

        private static SimulationConfig Config()
        {
            var overworld = new OverworldDefinition { EntranceRadius = 3f, FindRadius = 1f };
            overworld.StartingRegions.Add("green");
            overworld.Gates.Add(new GateSite { GateId = "mill", Entrance = new Vec3(-60f, 0f, 0f), Region = "green", KnownFromStart = true });
            overworld.Gates.Add(new GateSite { GateId = "bog", Entrance = new Vec3(0f, 0f, 60f), Region = "marsh", KnownFromStart = true });
            overworld.Gates.Add(new GateSite { GateId = "old-mill", Entrance = new Vec3(-60f, 0f, 20f), Region = "green", KnownFromStart = true });
            overworld.Gates.Add(new GateSite { GateId = "keep", Entrance = new Vec3(-60f, 0f, -20f), Region = "green", KnownFromStart = true });
            return new SimulationConfig
            {
                TickRate = 60,
                Progression = new ProgressionDefinition { Ranks = Ranks() },
                Gates = new[] { QuestGate("mill", "E"), QuestGate("bog", "D"), QuestGate("old-mill", "C", quest: false), BossQuestGate() },
                Hub = new HubDefinition { Centre = Town, Width = 20f, Length = 16f, BoardOffset = new Vec3(0f, 0f, 6f), ReturnCountdownSeconds = 2f },
                Overworld = overworld,
                StoryScenes = new[]
                {
                    new StorySceneDefinition { Id = "promotion-d", Trigger = StoryTrigger.RankPromotion, RankId = "D" },
                    new StorySceneDefinition { Id = "promotion-c", Trigger = StoryTrigger.RankPromotion, RankId = "C" },
                    new StorySceneDefinition { Id = "quest-mill", Trigger = StoryTrigger.RankUpQuestTaken, GateId = "mill" },
                },
            };
        }

        /// <summary>A hosted world: the host's own player owns it, as <c>HostSession.AddLocalPlayer</c> sets.</summary>
        private static SimulationWorld HostedWorld(int players = 1)
        {
            var world = new SimulationWorld(Config());
            for (var i = 1; i <= players; i++) world.AddPlayer(new PlayerId(i), world.HubJoinPosition(new PlayerId(i)));
            world.SetWorldOwner(Host);
            return world;
        }

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks = 1)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand>());
                all.AddRange(world.Events);
            }
            return all;
        }

        private static IEnumerable<string> Scenes(IEnumerable<SimulationEvent> events) => events.OfType<StorySceneStarted>().Select(s => s.SceneId);

        private static void ReadyUp(SimulationWorld world)
        {
            var ready = new Dictionary<PlayerId, PlayerCommand>();
            foreach (var id in world.PlayerIds) ready[id] = new PlayerCommand(0f, 0f, setReady: true);
            world.Step(ready);
        }

        /// <summary>Takes the party into <paramref name="gateId"/> (with the quest when asked), lets it clear, and brings them home.</summary>
        private static List<SimulationEvent> RunGate(SimulationWorld world, string gateId, bool quest)
        {
            Step(world);
            ReadyUp(world);
            Assert.That(world.TryStartGateFromHub(gateId, out var why, quest), Is.True, why);
            var events = Step(world, 5);
            world.LeaveGate();
            events.AddRange(Step(world, 5));
            return events;
        }

        // --- Levels no longer promote ---------------------------------------------------------------------

        [Test]
        public void ReachingALevelBandNeverPromotesTheWorld()
        {
            var world = HostedWorld();
            Step(world);

            world.RaiseToLevel(Host, 9);
            var events = Step(world, 5);

            Assert.That(world.WorldRank, Is.EqualTo("E"));
            Assert.That(events.OfType<RankPromoted>(), Is.Empty);
            Assert.That(Scenes(events), Is.Empty);
            Assert.That(world.IsOnBoard("bog"), Is.False, "the marsh stays closed");
        }

        [Test]
        public void ACharacterHasNoRankOfItsOwnItUsesTheWorlds()
        {
            var world = HostedWorld(players: 2);
            Step(world);

            world.RaiseToLevel(Guest, 9);
            Step(world);

            Assert.That(world.RankOf(Host), Is.EqualTo("E"));
            Assert.That(world.RankOf(Guest), Is.EqualTo("E"), "a high level does not give a guest a rank beyond the host's world");
        }

        [Test]
        public void TheSpecsProvisionalBandsAreTheDefault()
        {
            var progression = new ProgressionDefinition();

            Assert.That(progression.Ranks.Select(r => (r.Id, r.FirstLevel)),
                Is.EqualTo(new[] { ("E", 1), ("D", 16), ("C", 36), ("B", 56), ("A", 76), ("S", 96) }));
            Assert.That(progression.Ranks.Single(r => r.Id == "D").OpensRegions, Is.EqualTo(new[] { "fenward" }), "ticket 36: D opens Fenward mire");
            Assert.That(progression.Ranks.Single(r => r.Id == "B").OpensRegions, Is.EqualTo(new[] { "ashen" }), "ticket 36: B opens the Ashen steppe");
        }

        // --- The quest, the promotion and its scene ----------------------------------------------------------

        [Test]
        public void ClearingTheQuestGatePromotesTheWorldStraightAwayAndPlaysItsSceneAtHome()
        {
            var world = HostedWorld();
            Step(world);
            ReadyUp(world);
            Assert.That(world.IsRankUpQuestOffered("mill"), Is.True);
            Assert.That(world.TryStartGateFromHub("mill", out var why, true), Is.True, why);

            var inGate = Step(world, 5);
            Assert.That(inGate.OfType<GateCleared>().Count(), Is.EqualTo(1));
            Assert.That(inGate.OfType<RankPromoted>().Select(e => (e.Rank, e.Player)), Is.EqualTo(new[] { ("D", Host) }), "promoted on the clear, in the gate");
            Assert.That(world.WorldRank, Is.EqualTo("D"));
            Assert.That(world.IsRegionOpen("marsh"), Is.True, "and what the rank opens, at once");
            Assert.That(Scenes(inGate), Does.Not.Contain("promotion-d"), "but the scene waits for home");

            world.LeaveGate();
            var home = Step(world, 3);
            Assert.That(Scenes(home), Is.EqualTo(new[] { "promotion-d" }));
            Assert.That(world.IsOnBoard("bog"), Is.True);
            Assert.That(world.IsRankUpQuestOffered("mill"), Is.False, "the quest is spent once the world is past it");
        }

        [Test]
        public void ClearingTooEarlyGivesNoPromotionAndTheQuestStaysOnOffer()
        {
            var world = HostedWorld();

            var events = RunGate(world, "mill", quest: false);

            Assert.That(events.OfType<GateCleared>().Count(), Is.EqualTo(1), "it was cleared");
            Assert.That(events.OfType<RankPromoted>(), Is.Empty, "but not through the quest");
            Assert.That(world.WorldRank, Is.EqualTo("E"));
            Assert.That(world.IsRankUpQuestOffered("mill"), Is.True, "so no promotion is ever lost");

            var again = RunGate(world, "mill", quest: true);
            Assert.That(again.OfType<RankPromoted>().Select(e => e.Rank), Is.EqualTo(new[] { "D" }), "the second clear, through the quest");
        }

        [Test]
        public void ThereIsNoMinimumLevelForAQuest()
        {
            var world = HostedWorld();
            Assert.That(world.GetPlayer(Host).Level, Is.EqualTo(1));

            var events = RunGate(world, "mill", quest: true);

            Assert.That(events.OfType<RankPromoted>().Select(e => e.Rank), Is.EqualTo(new[] { "D" }));
        }

        [Test]
        public void AQuestIsOnlyOfferedWhereTheWorldStandsAtTheRankItPromotesFrom()
        {
            var world = HostedWorld();
            Step(world);
            Assert.That(world.IsRankUpQuestOffered("bog"), Is.False, "D's quest, in an E-rank world");
            Assert.That(world.IsRankUpQuestOffered("old-mill"), Is.False, "a gate with no quest");

            RunGate(world, "mill", quest: true);
            Assert.That(world.IsRankUpQuestOffered("bog"), Is.True, "now D's quest is next");

            // Asking for a quest that is not on offer is a plain run, with no promotion.
            var events = RunGate(world, "mill", quest: true);
            Assert.That(events.OfType<RankPromoted>(), Is.Empty);
            Assert.That(world.WorldRank, Is.EqualTo("D"));
        }

        [Test]
        public void TakingTheQuestMakesTheBossHarder()
        {
            var world = HostedWorld();
            Step(world);
            ReadyUp(world);
            world.TryStartGateFromHub("keep", out _, true);
            Step(world, 3);

            Assert.That(world.Gate.TakingRankUpQuest, Is.True);
            var boss = world.EnemyIds.Select(world.GetEnemy).Single(e => e.Definition.Boss != null);
            Assert.That(boss.MaxHealth, Is.EqualTo(1500), "150 % of the boss's health");

            var plain = HostedWorld();
            Step(plain);
            ReadyUp(plain);
            plain.TryStartGateFromHub("keep", out _);
            Step(plain, 3);
            Assert.That(plain.Gate.TakingRankUpQuest, Is.False);
            Assert.That(plain.EnemyIds.Select(plain.GetEnemy).Single(e => e.Definition.Boss != null).MaxHealth, Is.EqualTo(1000));
        }

        [Test]
        public void TakingTheQuestPlaysItsSceneOnEnteringTheGate()
        {
            var world = HostedWorld();
            Step(world);
            ReadyUp(world);
            world.TryStartGateFromHub("mill", out _, true);

            var events = Step(world, 2);

            Assert.That(Scenes(events), Does.Contain("quest-mill"));
            Assert.That(world.SeenStoryScenes, Has.Member("quest-mill"));
        }

        [Test]
        public void AWorldLoadedAtItsRankIsNotPromotedAgain()
        {
            var world = new SimulationWorld(Config());
            world.SetWorldRank("D");
            world.SetOpenRegions(new[] { "marsh" });
            world.SetSeenStoryScenes(new[] { "promotion-d" });
            world.AddPlayer(Host, world.HubJoinPosition(Host));
            world.SetWorldOwner(Host);
            world.RaiseToLevel(Host, 4);

            var events = Step(world, 3);

            Assert.That(events.OfType<RankPromoted>(), Is.Empty);
            Assert.That(Scenes(events), Is.Empty);
            Assert.That(world.WorldRank, Is.EqualTo("D"));
        }

        // --- The map opens ------------------------------------------------------------------------------

        [Test]
        public void APromotionOpensItsRegionsAndTheirGatesComeOnTheBoard()
        {
            var world = HostedWorld();
            Step(world);
            Assert.That(world.IsOnBoard("mill"), Is.True, "an E-rank gate in the starting region");
            Assert.That(world.IsOnBoard("bog"), Is.False, "the marsh is not open to an E-rank world");

            RunGate(world, "mill", quest: true);

            Assert.That(world.OpenRegions, Is.EqualTo(new[] { "marsh" }));
            Assert.That(world.IsOnBoard("bog"), Is.True, "the D promotion opens the marsh");
            Assert.That(world.IsGateLicensed("bog"), Is.True, "and the guild gives full XP there");
        }

        [Test]
        public void AHigherRankGateInAKnownRegionIsLicensedOnlyAtItsRank()
        {
            var world = HostedWorld();
            RunGate(world, "mill", quest: true);
            Assert.That(world.IsOnBoard("old-mill"), Is.False, "a C-rank gate, at D");
            Assert.That(world.TryStartGateFromHub("old-mill", out _), Is.False);
            Assert.That(world.IsRegionOpen("green"), Is.True, "its region is open; the rank is what is missing");

            RunGate(world, "bog", quest: true);
            Assert.That(world.IsOnBoard("old-mill"), Is.True, "at C");
        }

        // --- Co-op: the map and promotion are the host's world's ----------------------------------------

        [Test]
        public void AGuestsClearNeverPromotesTheHostsWorld()
        {
            var world = HostedWorld(players: 2);
            Step(world);
            ReadyUp(world);
            world.TryStartGateFromHub("mill", out _, true);
            world.SetAway(Host, true); // only the guest is in the run when it is cleared

            var events = Step(world, 5);

            Assert.That(events.OfType<GateCleared>().Count(), Is.EqualTo(1));
            Assert.That(events.OfType<RankPromoted>(), Is.Empty);
            Assert.That(world.WorldRank, Is.EqualTo("E"));
            Assert.That(world.IsRankUpQuestOffered("mill"), Is.True, "and the quest is still on offer");
        }

        [Test]
        public void AWorldWithoutAHostIsNeverPromoted()
        {
            // The test arena and other offline scenes have no host's world to promote.
            var world = new SimulationWorld(Config());
            world.AddPlayer(Host, world.HubJoinPosition(Host));
            Step(world);
            ReadyUp(world);
            world.TryStartGateFromHub("mill", out _, true);

            var events = Step(world, 5);

            Assert.That(events.OfType<RankPromoted>(), Is.Empty);
            Assert.That(world.WorldRank, Is.EqualTo("E"));
            Assert.That(world.IsRankUpQuestOffered("mill"), Is.False);
        }

        [Test]
        public void SnapshotsCarryTheWorldsRankOwnerAndTheQuestToGuests()
        {
            var world = HostedWorld(players: 2);
            Step(world);
            ReadyUp(world);
            world.TryStartGateFromHub("keep", out _, true);
            Step(world, 2);

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(guest.Gate.TakingRankUpQuest, Is.True, "a guest sees the run's quest");

            var done = HostedWorld(players: 2);
            RunGate(done, "mill", quest: true);
            var late = SimulationWorld.FromSnapshot(Config(), done.CaptureSnapshot());

            Assert.That(late.WorldRank, Is.EqualTo("D"));
            Assert.That(late.WorldOwner, Is.EqualTo(Host));
            Assert.That(late.IsOnBoard("bog"), Is.True, "the guest's board shows the host's map");
            Assert.That(late.SeenStoryScenes, Has.Member("promotion-d"), "so a guest's prediction never plays it again");
            Assert.That(Step(late, 3).OfType<RankPromoted>(), Is.Empty, "a guest's prediction does not promote again");
        }

        // --- The first mount ----------------------------------------------------------------------------

        [Test]
        public void TheWorldReachingDRankBringsEveryoneInItTheirFirstMount()
        {
            var world = HostedWorld(players: 2);
            Step(world);
            Assert.That(world.GetPlayer(Host).HasMount || world.GetPlayer(Guest).HasMount, Is.False, "E-rank hunters walk");

            var events = RunGate(world, "mill", quest: true);

            Assert.That(world.GetPlayer(Host).HasMount, Is.True);
            Assert.That(world.GetPlayer(Guest).HasMount, Is.True, "the first mount comes with the world reaching D, for everyone in it");
            Assert.That(events.OfType<MountGranted>().Select(e => e.Player), Is.EquivalentTo(new[] { Host, Guest }));
        }

        [Test]
        public void ALevelAloneBringsNoMount()
        {
            var world = HostedWorld(players: 2);
            world.RaiseToLevel(Guest, 9);
            Step(world, 3);

            Assert.That(world.GetPlayer(Guest).HasMount, Is.False);
        }
    }
}
