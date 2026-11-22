using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 120: at any stairs the party votes to camp or push on; camps spend shared food and the best kit.</summary>
    public class CampTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        private static SimulationConfig Config()
        {
            var gate = new GateDefinition { Id = "cellar", Name = "Cellar", StairsRoom = 0, StairsOffset = new Vec3(0f, 0f, 2f) };
            gate.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            var lower = new GateDefinition();
            lower.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            gate.Floors.Add(lower);
            return new SimulationConfig
            {
                TickRate = 60, PlayerMaxHealth = 100, PlayerMaxMana = 100,
                Foods = new[] { new FoodDefinition { Id = "ration", Name = "Ration", Rations = 1 } },
                CampingGear = new[] { new CampingGearDefinition { Id = "kit", Name = "Kit", WearPerCamp = 10 } },
                Gates = new[] { gate },
            };
        }

        private static SimulationWorld Run(int players, int rations, int kitCondition = 100, bool hurt = true)
        {
            var world = new SimulationWorld(Config());
            for (var i = 1; i <= players; i++) world.AddPlayer(new PlayerId(i), Vec3.Zero);
            if (rations > 0) world.GrantFood(A, "ration", rations);
            if (kitCondition >= 0) world.GrantCampingKit(A, "kit", kitCondition);
            world.StartGate("cellar");
            Step(world);
            if (hurt)
                foreach (var id in world.PlayerIds)
                {
                    world.DamagePlayerForTesting(id, 80);
                    world.SetManaForTesting(id, 0);
                }
            Step(world, 2);
            return world;
        }

        private static void Step(SimulationWorld world, int ticks = 1, Dictionary<PlayerId, string> say = null)
        {
            for (var i = 0; i < ticks; i++)
            {
                var commands = new Dictionary<PlayerId, PlayerCommand>();
                if (say != null && i == 0) foreach (var pair in say) commands[pair.Key] = new PlayerCommand(0f, 0f, sellItemId: pair.Value);
                world.Step(commands);
            }
        }

        /// <summary>A spot in the first room well clear of both stairs (they sit near the middle and the entrance).</summary>
        private static Vec3 Corner(SimulationWorld world)
        {
            var rect = world.Gate.Layout.Rooms[0];
            return new Vec3(rect.MaxX - 0.5f, 0f, rect.MaxZ - 0.5f);
        }

        private static void ToTheStairs(SimulationWorld world)
        {
            foreach (var id in world.PlayerIds) world.PlacePlayer(id, world.Gate.StairsDown.Value);
            Step(world, 2);
        }

        private static List<SimulationEvent> Vote(SimulationWorld world, params (PlayerId who, bool camp)[] votes)
        {
            var events = new List<SimulationEvent>();
            foreach (var (who, camp) in votes)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [who] = new PlayerCommand(0f, 0f, sellItemId: camp ? "camp:yes" : "camp:no") });
                events.AddRange(world.Events);
            }
            return events;
        }

        [Test]
        public void ReachingTheStairsOpensAVoteAndNothingMovesUntilEveryoneHasVoted()
        {
            var world = Run(2, rations: 2);
            ToTheStairs(world);
            Assert.That(world.Gate.CampVoteOpen, Is.True);
            Assert.That(world.Gate.Floor, Is.EqualTo(0));

            Vote(world, (A, true));
            Assert.That(world.Gate.CampVoteOpen, Is.True, "B has not voted");
            Assert.That(world.CampVotes[A], Is.True);

            Vote(world, (B, true));
            Assert.That(world.Gate.Floor, Is.EqualTo(1));
        }

        [Test]
        public void AGoodCampHealsAndRefillsEveryoneUsesARationEachAndWearsTheKit()
        {
            var world = Run(2, rations: 3);
            ToTheStairs(world);

            var events = Vote(world, (A, true), (B, true));

            Assert.That(events.OfType<CampMade>().Single().RationsUsed, Is.EqualTo(2));
            foreach (var id in world.PlayerIds)
            {
                Assert.That(world.GetPlayer(id).Health, Is.EqualTo(world.GetPlayer(id).MaxHealth), "healed fully");
                Assert.That(world.GetPlayer(id).Mana, Is.EqualTo(world.GetPlayer(id).MaxMana), "mana refilled");
                Assert.That(world.GetPlayer(id).CampDamagePercent, Is.EqualTo(100));
            }
            Assert.That(world.PartyRations(), Is.EqualTo(1));
            Assert.That(world.GetPlayer(A).CampKits.Single().Condition, Is.EqualTo(90));
        }

        [Test]
        public void ThreeRationsForFourHuntersRestoreSeventyFivePercent()
        {
            var world = Run(4, rations: 3);
            ToTheStairs(world);
            var before = world.GetPlayer(A).Health; // 20 of 100

            Vote(world, (A, true), (B, true), (new PlayerId(3), true), (new PlayerId(4), true));

            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(before + (100 - before) * 75 / 100));
            Assert.That(world.GetPlayer(A).Mana, Is.EqualTo(75));
            Assert.That(world.PartyRations(), Is.EqualTo(0));
        }

        [Test]
        public void AWornKitCostsFifteenPercentDamageAndNoKitThirtyAndHalvesTheRest()
        {
            var worn = Run(1, rations: 1, kitCondition: 20);
            ToTheStairs(worn);
            Vote(worn, (A, true));
            Assert.That(worn.GetPlayer(A).CampDamagePercent, Is.EqualTo(85));
            Assert.That(worn.GetPlayer(A).Health, Is.EqualTo(100), "food and a worn kit still heal fully");

            var bare = Run(1, rations: 1, kitCondition: -1);
            ToTheStairs(bare);
            var forecast = bare.ForecastCamp();
            Assert.That((forecast.NoGear, forecast.DamagePercent, forecast.RestorePercent), Is.EqualTo((true, 70, 50)), "the warning before the vote");
            Vote(bare, (A, true));
            Assert.That(bare.GetPlayer(A).CampDamagePercent, Is.EqualTo(70));
            Assert.That(bare.GetPlayer(A).Health, Is.EqualTo(20 + 80 * 50 / 100), "healing halved");
        }

        [Test]
        public void ThePenaltyLowersDamageDealtUntilTheNextGoodCamp()
        {
            var world = Run(1, rations: 2, kitCondition: -1);
            ToTheStairs(world);
            Vote(world, (A, true));
            Assert.That(world.GetPlayer(A).CampDamagePercent, Is.EqualTo(70));

            world.GrantFood(A, "ration", 1);
            world.GrantCampingKit(A, "kit");
            Step(world, 2);
            Assert.That(world.GetPlayer(A).CampKits, Is.Not.Empty);
            Step(world, 5);
            foreach (var id in world.PlayerIds) world.PlacePlayer(id, world.Gate.StairsUp.Value);
            Step(world, 3); // the lock releases once they step off; this is the arrival spot, so step away and back
            foreach (var id in world.PlayerIds) world.PlacePlayer(id, Corner(world));
            Step(world, 2);
            ToTheStairsUp(world);
            Vote(world, (A, true));
            Assert.That(world.GetPlayer(A).CampDamagePercent, Is.EqualTo(100), "a good camp clears it");
        }

        private static void ToTheStairsUp(SimulationWorld world)
        {
            foreach (var id in world.PlayerIds) world.PlacePlayer(id, world.Gate.StairsUp.Value);
            Step(world, 2);
        }

        [Test]
        public void ATieGoesToTheHostAndPushingOnSpendsNothing()
        {
            var world = Run(2, rations: 2);
            world.SetWorldOwner(B); // the host is B
            ToTheStairs(world);

            var events = Vote(world, (A, true), (B, false));

            Assert.That(events.OfType<CampMade>(), Is.Empty, "the host pushed on");
            Assert.That(world.Gate.Floor, Is.EqualTo(1));
            Assert.That(world.PartyRations(), Is.EqualTo(2));
            Assert.That(world.GetPlayer(A).CampKits.Single().Condition, Is.EqualTo(100));
            Assert.That(world.GetPlayer(A).Health, Is.EqualTo(20), "nobody healed");
        }

        [Test]
        public void LeavingTheStairsCancelsTheVoteAndSnapshotsCarryIt()
        {
            var world = Run(2, rations: 2);
            ToTheStairs(world);
            Vote(world, (A, true));

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());
            Assert.That(guest.Gate.CampVoteOpen, Is.True);
            Assert.That(guest.CampVotes[A], Is.True);

            world.PlacePlayer(B, Corner(world));
            Step(world, 2);
            Assert.That(world.Gate.CampVoteOpen, Is.False);
        }

        [Test]
        public void AnUpStairsOffersACampToo()
        {
            var world = Run(1, rations: 1);
            ToTheStairs(world);
            Vote(world, (A, false));
            Step(world, 3);
            foreach (var id in world.PlayerIds) world.PlacePlayer(id, Corner(world));
            Step(world, 2);

            ToTheStairsUp(world);

            Assert.That(world.Gate.CampVoteOpen, Is.True);
            Assert.That(world.Gate.CampDirection, Is.EqualTo(-1));
        }
    }
}
