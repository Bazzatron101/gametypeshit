using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// What a living town costs (ticket 171): a fully grown guild town's townsfolk, a herd and a pack nearby, and a full party of ten in the
    /// square. The host's tick and the snapshot each guest is sent are measured, and kept within budget; the numbers are written to the
    /// test's output for the ticket.
    /// </summary>
    public class LivingTownCostTest
    {
        private static SimulationConfig Config()
        {
            var overworld = new OverworldDefinition { MapOriginX = -1000f, MapOriginZ = -1000f, MapWidth = 2000f, MapDepth = 2000f };
            overworld.TownDevelopment.MaxWarDamagePercent = 0;
            overworld.StartingRegions.Add("green");
            var goblin = new EnemyDefinition { Name = "Goblin", MaxHealth = 10, MoveSpeed = 4f, AttackDamage = 0, AttackRange = 1f, StopDistance = 1f };
            overworld.Gates.Add(new GateSite { GateId = "den", Entrance = new Vec3(600f, 0f, 600f), Region = "green", KnownFromStart = true });
            overworld.Places.Add(new PlaceSite { Id = "guild", Name = "Guild Town", Kind = PlaceKind.Town, Position = Vec3.Zero, Radius = 80f });
            var layout = new TownLayout { PlaceId = "guild" };
            for (var b = 0; b < 50; b++) // the guild town: about fifty buildings
            {
                var a = b * 6.2832f / 50f;
                var r = 20f + (b % 3) * 18f;
                var at = new Vec3((float)System.Math.Cos(a) * r, 0f, (float)System.Math.Sin(a) * r);
                layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Door, Position = at + new Vec3(0f, 0f, 3f), Building = b });
                layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Inside, Position = at, Building = b });
                if (b % 5 == 0) layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Counter, Position = at + new Vec3(0f, 0f, -1f), Building = b, Work = "guild/shop-" + b });
            }
            for (var k = 0; k < 12; k++) layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Stall, Position = new Vec3(k * 2f - 12f, 0f, 10f) });
            for (var k = 0; k < 8; k++) layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Square, Position = new Vec3(k * 2f - 8f, 0f, -10f) });
            overworld.Towns.Add(layout);
            overworld.WildSites.Add(new WildSite { Position = new Vec3(0f, 0f, 200f), Habitat = Habitats.Fields });
            overworld.Packs = new RoamingPacksDefinition { PacksPerRegion = 3, PackSize = 3, SiteSpacing = 300f };
            var hare = new AnimalDefinition { Id = "hare", Name = "Hare", HerdMin = 4, HerdMax = 4 };
            hare.Habitats.Add(Habitats.Fields);
            var townsfolk = new TownsfolkDefinition { GuildTownCount = 26 };
            townsfolk.Species.AddRange(new[] { "kangaroo", "koala", "wombat", "quokka" });
            return new SimulationConfig
            {
                TickRate = 30, PlayerMoveSpeed = 5f, Hub = new HubDefinition { Centre = Vec3.Zero }, Overworld = overworld,
                Gates = new[] { new GateDefinition { Id = "den", Name = "Den", Rooms = { new RoomDefinition { Spawns = { new RoomSpawn(goblin, Vec3.Zero) } } } } },
                Animals = new[] { hare }, Townsfolk = townsfolk,
            };
        }

        [Test]
        public void AFullTownWithAFullPartyStaysWithinBudget()
        {
            var world = new SimulationWorld(Config());
            world.SetTownDevelopment(new[] { new KeyValuePair<string, int>("guild", 10) }); // grown: the most people
            for (var i = 1; i <= 10; i++) world.AddPlayer(new PlayerId(i), new Vec3(i * 1.5f - 8f, 0f, 2f));
            var commands = world.PlayerIds.ToDictionary(id => id, id => new PlayerCommand(id.Value % 2 == 0 ? 0.3f : -0.3f, 0.2f));
            for (var i = 0; i < 60; i++) world.Step(commands); // everyone out and about
            var folk = world.TownsfolkCount;

            var clock = Stopwatch.StartNew();
            const int ticks = 600;
            for (var i = 0; i < ticks; i++) world.Step(commands);
            var perTick = clock.Elapsed.TotalMilliseconds / ticks;

            // What one guest is sent: their surroundings, against the last world they were sent (ADR 0021).
            var viewer = new PlayerId(1);
            var before = world.CaptureSnapshot(world.InterestOf(viewer, 120f));
            world.Step(commands);
            var after = world.CaptureSnapshot(world.InterestOf(viewer, 120f));
            var message = new SnapshotMessage { Tick = world.Tick, World = after };
            var delta = Wire.Snapshot(message, before).Length;
            var whole = Wire.Snapshot(message).Length;

            // The same without the townsfolk, to see their share.
            var empty = Config();
            empty.Townsfolk = new TownsfolkDefinition { GuildTownCount = 0 };
            empty.Overworld.Towns.Clear();
            var quiet = new SimulationWorld(empty);
            for (var i = 1; i <= 10; i++) quiet.AddPlayer(new PlayerId(i), new Vec3(i * 1.5f - 8f, 0f, 2f));
            for (var i = 0; i < 60; i++) quiet.Step(commands);
            var quietBefore = quiet.CaptureSnapshot(quiet.InterestOf(viewer, 120f));
            quiet.Step(commands);
            var quietDelta = Wire.Snapshot(new SnapshotMessage { Tick = quiet.Tick, World = quiet.CaptureSnapshot(quiet.InterestOf(viewer, 120f)) }, quietBefore).Length;

            TestContext.WriteLine($"{folk} townsfolk, {world.EnemyIds.Count()} animals and monsters, 10 hunters: {perTick:0.000} ms a tick (host); " +
                                  $"a guest's snapshot {delta} B against the last ({whole} B whole); without the townsfolk {quietDelta} B");
            Assert.That(folk, Is.GreaterThanOrEqualTo(35), "a grown guild town is busy");
            Assert.That(perTick, Is.LessThan(2.5), "the host's tick stays a small part of a 33 ms frame");
            Assert.That(delta - quietDelta, Is.LessThan(1500), "the townsfolk add under 1.5 KB to a guest's snapshot");
        }
    }
}
