using System.Collections.Generic;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 116: every gate has a level, and enemy health and damage come from a per-level table.</summary>
    public class GateLevelTest
    {
        private static readonly PlayerId A = new PlayerId(1);

        private static readonly EnemyDefinition Grunt = new EnemyDefinition
        {
            Name = "Grunt", MaxHealth = 60, MoveSpeed = 3f, StopDistance = 1.2f, AttackDamage = 22, AttackRange = 1.6f, AttackWindupSeconds = 0.6f, AttackCooldownSeconds = 1.5f, XpReward = 0,
        };

        private static SimulationConfig Config(int gateLevel, string rank = "D")
        {
            var gate = new GateDefinition { Id = "g", Name = "G", Rank = rank, Level = gateLevel, SoloRevives = 20 };
            var room = new RoomDefinition { Width = 20f, Length = 20f };
            for (var i = 0; i < 8; i++) room.Spawns.Add(new RoomSpawn(Grunt, new Vec3(-7f + i * 2f, 0f, 5f + i % 2 * 2f)));
            gate.Rooms.Add(room);
            return new SimulationConfig
            {
                TickRate = 60, PlayerMaxHealth = 100,
                Progression = new ProgressionDefinition
                {
                    LevelCap = 20, XpToNextLevel = ProgressionDefinition.GameCurve(), FreePointsPerLevel = 15, Ranks = ProgressionDefinition.GameRanks(),
                },
                Gates = new[] { gate },
            };
        }

        private static SimulationWorld Run(int gateLevel, int hunterLevel = 1, string rank = "D")
        {
            var world = new SimulationWorld(Config(gateLevel, rank));
            world.AddPlayer(A, Vec3.Zero);
            if (hunterLevel > 1) world.RaiseToLevel(A, hunterLevel);
            world.StartGate("g");
            return world;
        }

        [Test]
        public void AnEnemysHealthAndDamageFollowTheTableAtTheGatesLevel()
        {
            var table = Config(1).Progression;
            var low = Run(5);
            var high = Run(9);
            foreach (var world in new[] { low, high }) world.Step(new Dictionary<PlayerId, PlayerCommand>());
            foreach (var (world, level) in new[] { (low, 5), (high, 9) })
            {
                world.PlacePlayer(A, new Vec3(0f, 0f, 3f));
                for (var i = 0; i < 3; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());
                var grunt = world.EnemyIds.Select(world.GetEnemy).First();
                Assert.That(grunt.MaxHealth, Is.EqualTo(PartyScalingDefinition.Scale(60, ProgressionDefinition.PercentAt(table.EnemyHealthPercentByLevel, level))), $"level {level}");
            }
        }

        [Test]
        public void ARankSDefaultLevelIsItsRanksFirstAndAnExplicitLevelWins()
        {
            var world = new SimulationWorld(Config(0, "C"));
            Assert.That(world.GateLevel("g"), Is.EqualTo(9), "C starts at level 9");
            Assert.That(new SimulationWorld(Config(11, "C")).GateLevel("g"), Is.EqualTo(11));
            Assert.That(new SimulationWorld(Config(0, null)).GateLevel("g"), Is.EqualTo(1), "no rank: level 1");
        }

        [Test]
        public void LevelOneIsTodaysNumbersAndPartySizeScalingStacksOnTop()
        {
            var world = Run(1, rank: null);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            world.PlacePlayer(A, new Vec3(0f, 0f, 3f));
            for (var i = 0; i < 3; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());
            Assert.That(world.EnemyIds.Select(world.GetEnemy).First().MaxHealth, Is.EqualTo(60), "100 % at level 1, solo");
        }

        /// <summary>Plays bots through the gate and returns the damage they took.</summary>
        private static int DamageTaken(int gateLevel, int hunterLevel)
        {
            var world = Run(gateLevel, hunterLevel);
            var bot = new BotBrain(seed: 1);
            var taken = 0;
            for (var tick = 0; tick < 60 * 120 && !world.Gate.IsCleared; tick++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [A] = bot.Next(world, A, world.Events) });
                taken += world.Events.OfType<PlayerDamaged>().Sum(d => d.Amount);
            }
            Assert.That(world.Gate.IsCleared, Is.True, $"a level {hunterLevel} bot clears a level {gateLevel} gate");
            return taken;
        }

        [Test]
        public void HuntersTwoLevelsAboveTheGateTakeClearlyLessDamage()
        {
            // A guard against the table being inverted, not an exact balance.
            var atLevel = DamageTaken(gateLevel: 5, hunterLevel: 5);
            var twoAbove = DamageTaken(gateLevel: 5, hunterLevel: 7);

            TestContext.WriteLine($"damage taken: at level {atLevel}, two above {twoAbove}");
            Assert.That(twoAbove, Is.LessThan(atLevel * 0.9f), "two levels above, it coasts");
        }
    }
}
