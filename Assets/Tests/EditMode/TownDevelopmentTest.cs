using System.Collections.Generic;
using System.IO;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Towns develop as hunters clear their region and the story moves on (ticket 91): levels, caps, the war's gradient, saving.</summary>
    public class TownDevelopmentTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 HubCentre = new Vec3(0f, 0f, -60f);

        private static GateDefinition Gate(string id)
        {
            var gate = new GateDefinition
            {
                Id = id, Name = id,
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
            return gate;
        }

        private static PlaceSite Place(string id, PlaceKind kind, float x, float z, string region = null) =>
            new PlaceSite { Id = id, Name = id, Kind = kind, Position = new Vec3(x, 0f, z), Radius = 20f, Region = region };

        private static SimulationConfig Config(bool withStory = false)
        {
            var overworld = new OverworldDefinition { MapOriginX = 0f, MapOriginZ = 0f, MapWidth = 1000f, MapDepth = 1000f };
            overworld.Gates.Add(new GateSite { GateId = "north-gate", Entrance = new Vec3(100f, 0f, 900f), Region = "north", KnownFromStart = true });
            overworld.Gates.Add(new GateSite { GateId = "south-gate", Entrance = new Vec3(900f, 0f, 100f), Region = "south", KnownFromStart = true });
            overworld.Places.Add(Place("nw-village", PlaceKind.Village, 50f, 950f));              // near the north gate: its region by nearest gate
            overworld.Places.Add(Place("se-village", PlaceKind.Village, 950f, 50f));
            overworld.Places.Add(Place("se-castle", PlaceKind.Castle, 940f, 60f));
            overworld.Places.Add(Place("nw-castle", PlaceKind.Castle, 60f, 940f));
            overworld.Places.Add(Place("named", PlaceKind.Village, 500f, 500f, "south")); // names its region
            var config = new SimulationConfig
            {
                TickRate = 60,
                Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
                Hub = new HubDefinition { Centre = HubCentre, Width = 30f, Length = 20f },
                Overworld = overworld,
                Gates = new[] { Gate("north-gate"), Gate("south-gate") },
            };
            if (withStory) config.StoryScenes = new[] { new StorySceneDefinition { Id = "arrival", Trigger = StoryTrigger.FirstHubArrival } };
            return config;
        }

        private static SimulationWorld World(SimulationConfig config = null)
        {
            var world = new SimulationWorld(config ?? Config());
            world.AddPlayer(P, HubCentre);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        private static void Clear(SimulationWorld world, string gate)
        {
            var none = new Dictionary<PlayerId, PlayerCommand>();
            world.StartGate(gate);
            world.PlacePlayer(P, new Vec3(0f, 0f, 10f));
            world.Step(none);
            world.DamageEnemy(world.EnemyIds.Single(), P, 100);
            world.Step(none);
            world.LeaveGate();
            world.Step(none);
        }

        [Test]
        public void AClearGivesTheTownsOfItsRegionPointsAndNoOthers()
        {
            var world = World();

            Clear(world, "north-gate");

            Assert.That(world.TownPoints("nw-village"), Is.EqualTo(2), "the nearest gate's region");
            Assert.That(world.TownPoints("nw-castle"), Is.EqualTo(2));
            Assert.That(world.TownPoints("se-village"), Is.Zero, "another region");
            Assert.That(world.TownPoints("named"), Is.Zero, "it names the south region");
            Clear(world, "south-gate");
            Assert.That(world.TownPoints("named"), Is.EqualTo(2));
            Assert.That(world.TownPoints("se-village"), Is.EqualTo(2));
        }

        [Test]
        public void ARepeatClearAddsNothingAndStoryProgressDevelopsEveryTown()
        {
            var world = World(Config(withStory: true));
            Assert.That(world.SeenStoryScenes, Is.EqualTo(new[] { "arrival" }), "the first hub arrival told its scene");
            Assert.That(world.Overworld.Places.All(p => world.TownPoints(p.Id) == 1), Is.True, "a point for the story, everywhere");

            Clear(world, "north-gate");
            var once = world.TownPoints("nw-village");
            Clear(world, "north-gate");

            Assert.That(world.TownPoints("nw-village"), Is.EqualTo(once), "only a gate's first clear counts");
            Assert.That(once, Is.EqualTo(3));
        }

        [Test]
        public void ALevelNeedsItsPointsAndTheCapsAreTwoAndFourForADangerousCastle()
        {
            var world = World();
            Assert.That(world.TownLevel("nw-village"), Is.Zero, "a town starts at its generated look");
            Assert.That(world.TownMaxLevel(world.Overworld.Places.Single(p => p.Id == "nw-village")), Is.EqualTo(2));
            Assert.That(world.TownMaxLevel(world.Overworld.Places.Single(p => p.Id == "nw-castle")), Is.EqualTo(2), "a castle in the safe north-west is an ordinary town");
            Assert.That(world.TownMaxLevel(world.Overworld.Places.Single(p => p.Id == "se-castle")), Is.EqualTo(4), "a castle in a dangerous area has up to four");

            world.AddTownDevelopment("se-castle", 3);
            Assert.That(world.TownLevel("se-castle"), Is.Zero);
            world.AddTownDevelopment("se-castle", 1);
            Assert.That(world.TownLevel("se-castle"), Is.EqualTo(1), "4 points: level 1");
            world.AddTownDevelopment("se-castle", 6);
            Assert.That(world.TownLevel("se-castle"), Is.EqualTo(2), "10 points: level 2");
            world.AddTownDevelopment("se-castle", 100);
            Assert.That(world.TownLevel("se-castle"), Is.EqualTo(4));

            world.AddTownDevelopment("nw-village", 1000);
            Assert.That(world.TownLevel("nw-village"), Is.EqualTo(2), "an ordinary town stops at two");
        }

        [Test]
        public void TheWarDamageIsWorstInTheSouthEastAndDevelopingRestoresIt()
        {
            var world = World();
            var places = world.Overworld.Places;
            int Start(string id) => world.TownStartDamagePercent(places.Single(p => p.Id == id));

            Assert.That(Start("nw-village"), Is.LessThan(10), "the north-west starts whole");
            Assert.That(Start("se-village"), Is.GreaterThan(70), "the south-east starts badly damaged");
            Assert.That(Start("named"), Is.InRange(35, 45), "the middle, half way");
            Assert.That(world.TownWarDamagePercent("se-village"), Is.EqualTo(Start("se-village")), "none restored at level 0");

            world.AddTownDevelopment("se-village", 4);
            Assert.That(world.TownWarDamagePercent("se-village"), Is.EqualTo(Start("se-village") / 2), "half restored at level 1 of 2");
            world.AddTownDevelopment("se-village", 6);
            Assert.That(world.TownWarDamagePercent("se-village"), Is.Zero, "whole at the top level");
        }

        [Test]
        public void DevelopmentOnlyGrowsAndABountyHasAWayIn()
        {
            var world = World();
            world.AddTownDevelopment("se-village", 5);
            world.AddTownDevelopment("se-village", -3);
            world.AddTownDevelopment("se-village", 0);

            Assert.That(world.TownPoints("se-village"), Is.EqualTo(5));
            Assert.Throws<System.ArgumentException>(() => world.AddTownDevelopment("nowhere", 1));
            world.SetTownDevelopment(new Dictionary<string, int>());
            Assert.That(world.TownPoints("se-village"), Is.Zero, "only a load replaces it");
        }

        [Test]
        public void TheTownsDevelopmentIsSavedWithTheHostsWorldAndSentToGuests()
        {
            var root = Path.Combine(Path.GetTempPath(), "hs-towns-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var saves = new WorldSaves(root);
                var record = saves.LoadOrNew();
                record.TownDevelopment["se-village"] = 7;
                record.TownDevelopment["nw-village"] = 2;
                saves.Save(record);

                var loaded = new WorldSaves(root).LoadOrNew();
                Assert.That(loaded.TownDevelopment, Is.EquivalentTo(new Dictionary<string, int> { ["se-village"] = 7, ["nw-village"] = 2 }));

                var world = World();
                world.SetTownDevelopment(loaded.TownDevelopment);
                var copy = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
                Assert.That(copy.TownLevel("se-village"), Is.EqualTo(1));
                Assert.That(copy.TownPoints("se-village"), Is.EqualTo(7));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        [Test]
        public void AnOlderWorldStartsEveryTownAtItsFirstLevel()
        {
            var root = Path.Combine(Path.GetTempPath(), "hs-towns-old-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                var path = new WorldSaves(root).FilePath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var w = new BinaryWriter(File.Create(path)))
                {
                    // Format 7, as ticket 136 wrote it: no town development after the map.
                    w.Write(System.Text.Encoding.ASCII.GetBytes("HSWD"));
                    w.Write((byte)7);
                    w.Write(1); w.Write("north-gate");   // cleared gates
                    w.Write(0);                          // story scenes
                    w.Write(0); w.Write(0);              // found gates, open regions
                    w.Write(false);                      // no rank
                    w.Write(1); w.Write("north-gate"); w.Write(1); // clear counts
                    w.Write(1); w.Write(0);              // day, tick
                    w.Write(0);                          // found places
                    w.Write(0);                          // map bits
                }

                var loaded = new WorldSaves(root).LoadOrNew();

                Assert.That(loaded.ClearedGates, Is.EqualTo(new[] { "north-gate" }));
                Assert.That(loaded.TownDevelopment, Is.Empty, "no backfill: every town at its first level");
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }
}
