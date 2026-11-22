using System.Collections.Generic;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 141: the world's day clock.</summary>
    public class DayClockTest
    {
        private static SimulationConfig Config() => new SimulationConfig { TickRate = 10, DayLengthMinutes = 1f }; // 600 ticks a day

        private static void Step(SimulationWorld world, int ticks)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());
        }

        [Test]
        public void ANewWorldStartsAtSevenInTheMorningOnDayOne()
        {
            var world = new SimulationWorld(Config());
            Assert.That((world.Day, world.HourOfDay), Is.EqualTo((1, 7f)));
        }

        [Test]
        public void TheDayRollsOverAfterADaysTicks()
        {
            var world = new SimulationWorld(Config());
            Step(world, 600 - 175 - 1); // 07:00 is tick 175 of 600
            Assert.That(world.Day, Is.EqualTo(1));
            Step(world, 1);
            Assert.That((world.Day, world.TickOfDay), Is.EqualTo((2, 0)));
            Step(world, 600);
            Assert.That(world.Day, Is.EqualTo(3));
        }

        [Test]
        public void ASavedTimeComesBack()
        {
            var world = new SimulationWorld(Config());
            world.SetWorldTime(5, 300);
            Assert.That((world.Day, world.TickOfDay, world.HourOfDay), Is.EqualTo((5, 300, 12f)));
        }

        [Test]
        public void AGuestsClockMatchesTheHosts()
        {
            var world = new SimulationWorld(Config());
            Step(world, 700);
            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That((guest.Day, guest.TickOfDay), Is.EqualTo((world.Day, world.TickOfDay)));
        }

        [Test]
        public void TheWorldSaveKeepsTheTime()
        {
            var root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hs-day-" + System.Guid.NewGuid());
            try
            {
                var saves = new HunterSystem.Game.WorldSaves(root);
                var record = saves.LoadOrNew();
                record.Day = 4;
                record.TickOfDay = 321;
                saves.Save(record);
                var loaded = new HunterSystem.Game.WorldSaves(root).LoadOrNew();
                Assert.That((loaded.Day, loaded.TickOfDay), Is.EqualTo((4, 321)));
            }
            finally { if (System.IO.Directory.Exists(root)) System.IO.Directory.Delete(root, true); }
        }
    }
}
