using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 143: the host's world counts each gate's clears, and the guild shows the reward list after enough of them.</summary>
    public class ClearCountTest
    {
        private static readonly PlayerId Host = new PlayerId(1);
        private static readonly ModifierDefinition Prize = new ModifierDefinition { Id = "prize", Name = "Prize", AppliesToTag = "fire", DamagePercent = 10 };

        private static SimulationConfig Config()
        {
            var gate = new GateDefinition { Id = "den", Name = "Den", Rooms = { new RoomDefinition { Width = 10f, Length = 10f } } };
            gate.RewardPool.Add(Prize);
            return new SimulationConfig
            {
                TickRate = 60,
                Gates = new[] { gate },
                Hub = new HubDefinition { Centre = new Vec3(-80f, 0f, 0f), Width = 20f, Length = 16f, BoardOffset = new Vec3(0f, 0f, 6f), ReturnCountdownSeconds = 2f },
                RewardRevealClears = 3,
            };
        }

        private static void Step(SimulationWorld world, int ticks = 1)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());
        }

        private static void Clear(SimulationWorld world)
        {
            world.StartGate("den"); // an empty one-room gate clears at once
            Step(world, 5);
            world.LeaveGate();
            Step(world, 5);
        }

        private static SimulationWorld World()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(Host, world.HubJoinPosition(Host));
            return world;
        }

        [Test]
        public void EveryClearRaisesTheCountAndTheListAppearsAtTheThreshold()
        {
            var world = World();
            Assert.That(world.ClearCountOf("den"), Is.Zero);
            Assert.That(world.AreRewardsRevealed("den"), Is.False);

            Clear(world);
            Clear(world);
            Assert.That(world.ClearCountOf("den"), Is.EqualTo(2));
            Assert.That(world.AreRewardsRevealed("den"), Is.False, "two of three");

            Clear(world);
            Assert.That(world.AreRewardsRevealed("den"), Is.True);
            Assert.That(world.GateRewardList("den"), Is.EqualTo(new[] { Prize }));
        }

        [Test]
        public void TheWorldSaveSetsTheCountsBack()
        {
            var world = World();
            world.SetClearCounts(new Dictionary<string, int> { ["den"] = 3 });
            Assert.That(world.AreRewardsRevealed("den"), Is.True);
        }

        [Test]
        public void AGuestSeesTheHostsCount()
        {
            var world = World();
            Clear(world);
            Clear(world);

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            Assert.That(guest.ClearCountOf("den"), Is.EqualTo(2));
        }
    }
}
