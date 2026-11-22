using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 136: the host's world reveals the map as hunters walk and find places.</summary>
    public class MapRevealTest
    {
        private static readonly PlayerId A = new PlayerId(1);

        private static SimulationConfig Config()
        {
            var overworld = new OverworldDefinition { MapOriginX = -2000f, MapOriginZ = -2000f, MapWidth = 4000f, MapDepth = 4000f };
            overworld.Gates.Add(new GateSite { GateId = "g", Entrance = new Vec3(1000f, 0f, 1000f), Region = "r", KnownFromStart = true });
            overworld.Places.Add(new PlaceSite { Id = "castle", Name = "Castle", Kind = PlaceKind.Castle, Position = new Vec3(-1000f, 0f, -1000f), Radius = 40f });
            overworld.Places.Add(new PlaceSite { Id = "hamlet", Name = "Hamlet", Kind = PlaceKind.Village, Position = new Vec3(0f, 0f, 1500f), Radius = 30f });
            return new SimulationConfig
            {
                TickRate = 60,
                Gates = new[] { new GateDefinition { Id = "g", Name = "G", Rooms = { new RoomDefinition() } } },
                Hub = new HubDefinition { Centre = new Vec3(0f, 0f, 0f), Width = 20f, Length = 16f },
                Overworld = overworld,
            };
        }

        private static SimulationWorld World(Vec3? at = null)
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, at ?? new Vec3(500f, 0f, -500f));
            return world;
        }

        private static void Step(SimulationWorld world, int ticks = 12)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());
        }

        [Test]
        public void TheStartRevealsTheGuildTownAndEachKnownGate()
        {
            var world = World();
            Step(world);
            Assert.That(world.IsRevealed(0f, 400f), Is.True, "inside the guild town's 500 m");
            Assert.That(world.IsRevealed(0f, 700f), Is.False, "outside it");
            Assert.That(world.IsRevealed(1050f, 1000f), Is.True, "a known gate's 100 m");
            Assert.That(world.IsRevealed(1300f, 1000f), Is.False);
        }

        [Test]
        public void WalkingRevealsAHundredMetresRoundTheHunter()
        {
            var world = World();
            Step(world);
            Assert.That(world.IsRevealed(500f, -500f), Is.True);
            Assert.That(world.IsRevealed(590f, -500f), Is.True);
            Assert.That(world.IsRevealed(640f, -500f), Is.False, "past 100 m");
        }

        [Test]
        public void FindingACastleRevealsEightHundredMetresAndAVillageThreeHundred()
        {
            var world = World(new Vec3(-1000f, 0f, -980f)); // within the castle's edge
            Step(world);
            Assert.That(world.FoundPlaces, Is.EquivalentTo(new[] { "castle" }));
            Assert.That(world.IsRevealed(-1000f, -300f), Is.True, "700 m from the castle");
            Assert.That(world.IsRevealed(-1000f, -150f), Is.False, "850 m");

            world.PlacePlayer(A, new Vec3(0f, 0f, 1480f));
            Step(world);
            Assert.That(world.FoundPlaces, Is.EquivalentTo(new[] { "castle", "hamlet" }));
            Assert.That(world.IsRevealed(0f, 1780f), Is.True, "a village's 300 m");
            Assert.That(world.IsRevealed(0f, 1900f), Is.False);
        }

        [Test]
        public void AGuestSeesTheHostsMap()
        {
            var world = World(new Vec3(-1000f, 0f, -980f));
            Step(world);

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            Assert.That(guest.IsRevealed(-1000f, -300f), Is.True);
            Assert.That(guest.FoundPlaces, Is.EquivalentTo(new[] { "castle" }));
            Assert.That(guest.RevealedCellCount, Is.EqualTo(world.RevealedCellCount));
        }

        [Test]
        public void TheMapSurvivesASaveAndAnOldWorldHasOnlyItsStart()
        {
            var world = World(new Vec3(-1000f, 0f, -980f));
            Step(world);
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hs-map-" + System.Guid.NewGuid());
            try
            {
                var saves = new HunterSystem.Game.WorldSaves(root);
                var record = saves.LoadOrNew();
                record.MapBits = world.RevealedBits();
                record.FoundPlaces = world.FoundPlaces.ToList();
                saves.Save(record);

                var loaded = new HunterSystem.Game.WorldSaves(root).LoadOrNew();
                var next = World(new Vec3(1500f, 0f, -1500f));
                next.SetMap(loaded.MapBits, loaded.FoundPlaces);
                Step(next, 1);
                Assert.That(next.IsRevealed(-1000f, -300f), Is.True, "found last time");
                Assert.That(next.FoundPlaces, Contains.Item("castle"));

                var fresh = World(new Vec3(1500f, 0f, -1500f));
                Step(fresh, 1);
                Assert.That(fresh.IsRevealed(-1000f, -300f), Is.False, "a world with no saved map has only its start");
            }
            finally { if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true); }
        }
    }
}
