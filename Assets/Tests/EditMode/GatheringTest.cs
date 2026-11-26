using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 128: gathering spots that regrow after a game day, for each hunter on their own.</summary>
    public class GatheringTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);
        private static readonly Vec3 SpotAt = new Vec3(100f, 0f, 100f);

        private static GateDefinition Gate(string id, string rank) => new GateDefinition { Id = id, Name = id, Rank = rank, Rooms = { new RoomDefinition() } };

        private static SimulationConfig Config()
        {
            var overworld = new OverworldDefinition { LeakRadius = 10f };
            overworld.Gates.Add(new GateSite { GateId = "easy", Entrance = new Vec3(300f, 0f, 0f), Region = "g", KnownFromStart = true });
            overworld.Gates.Add(new GateSite { GateId = "hard", Entrance = new Vec3(0f, 0f, 300f), Region = "g", KnownFromStart = true });
            overworld.GatherSpots.Add(new GatherSpot { Id = "oak", Position = SpotAt, MaterialId = "wood-e", Tier = "E" });
            return new SimulationConfig
            {
                TickRate = 10, DayLengthMinutes = 1f, // 600 ticks a day
                Progression = new ProgressionDefinition { Ranks = ProgressionDefinition.GameRanks() },
                Gates = new[] { Gate("easy", "E"), Gate("hard", "B") },
                Hub = new HubDefinition { Centre = new Vec3(-80f, 0f, 0f), Width = 20f, Length = 16f },
                Overworld = overworld,
                Materials = GatherSpotPlanner.Kinds.SelectMany(k => new[] { "e", "c" }.Select(t => new MaterialDefinition { Id = $"{k}-{t}", Name = k, Tier = t.ToUpperInvariant() })).ToArray(),
            };
        }

        private static SimulationWorld World(params PlayerId[] players)
        {
            var world = new SimulationWorld(Config());
            foreach (var id in players) world.AddPlayer(id, SpotAt);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        private static void Gather(SimulationWorld world, PlayerId who) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [who] = new PlayerCommand(0f, 0f, action: PlayerAction.Gather()) });

        private static void Wait(SimulationWorld world, int ticks)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());
        }

        [Test]
        public void GatheringGivesTwoToFourOfTheSpotsMaterialAndEmptiesItForThatHunter()
        {
            var world = World(A);
            var spot = world.GatherSpots.Single();
            Assert.That(world.IsSpotFull(A, spot), Is.True);

            Gather(world, A);

            Assert.That(world.MaterialCount(A, "wood-e"), Is.InRange(2, 4));
            Assert.That(world.IsSpotFull(A, spot), Is.False);
            var had = world.MaterialCount(A, "wood-e");
            Gather(world, A);
            Assert.That(world.MaterialCount(A, "wood-e"), Is.EqualTo(had), "empty until it regrows");
        }

        [Test]
        public void ItRegrowsAGameDayLater()
        {
            var world = World(A);
            Gather(world, A);
            Wait(world, 590);
            Assert.That(world.IsSpotFull(A, world.GatherSpots.Single()), Is.False, "not yet a day");

            Wait(world, 20);
            Assert.That(world.IsSpotFull(A, world.GatherSpots.Single()), Is.True);
        }

        [Test]
        public void AFriendCanStillGatherWhatYouTook()
        {
            var world = World(A, B);
            Gather(world, A);
            Gather(world, B);
            Assert.That(world.MaterialCount(B, "wood-e"), Is.InRange(2, 4));
        }

        [Test]
        public void TheTimeGatheredIsSavedAndSnapshotted()
        {
            var world = World(A);
            Gather(world, A);

            var record = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(A)));
            Assert.That(record.GatheredAt, Contains.Key("oak"));
            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(guest.IsSpotFull(A, guest.GatherSpots.Single()), Is.False);
            Assert.That(CharacterCodec.Decode(CharacterCodec.EncodeVersion10ForTests(new CharacterRecord())).GatheredAt, Is.Empty);
        }

        [Test]
        public void OnlyHigherRankGatesHaveRareSpotsAndThoseSitInsideTheirLeakZone()
        {
            var config = Config();
            config.Overworld.GatherSpots.Clear();
            var spots = GatherSpotPlanner.Plan(config);

            var rare = spots.Where(s => s.Tier == "C").ToList();
            Assert.That(rare, Is.Not.Empty);
            var hard = config.Overworld.Gates.Single(g => g.GateId == "hard").Entrance;
            foreach (var spot in rare)
            {
                var d = new Vec3(spot.Position.X - hard.X, 0f, spot.Position.Z - hard.Z).Length;
                Assert.That(d, Is.LessThanOrEqualTo(config.Overworld.LeakRadius), $"{spot.Id} is in the leak zone of the B-rank gate");
            }
            Assert.That(spots.Where(s => s.Id.StartsWith("spot-easy")).All(s => s.Tier == "E"), Is.True);
        }
    }
}
