using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 129: ore veins in gates, once per game day per hunter, and a race's special material from its kills.</summary>
    public class MiningAndDropsTest
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        private static readonly RaceDefinition Goblins = new RaceDefinition { Id = "goblins", Name = "Goblins", SpecialMaterialId = "goblin-trinket" };

        private static EnemyDefinition Grunt(bool boss = false) => new EnemyDefinition
        {
            Name = "Goblin", MaxHealth = 10, MoveSpeed = 0f, AttackDamage = 0, XpReward = 0, Race = Goblins,
            Boss = boss ? new BossDefinition { Attacks = { new BossAttackDefinition { Kind = BossAttackKind.Slam, Damage = 1, WindupSeconds = 0.5f, CooldownSeconds = 1f, Radius = 1f } } } : null,
        };

        private static SimulationConfig Config()
        {
            var gate = new GateDefinition { Id = "mine", Name = "Mine", Rank = "C", Rooms = { new RoomDefinition { Width = 10f, Length = 10f } } };
            gate.Rooms[0].Veins.Add(new Vec3(2f, 0f, 2f));
            return new SimulationConfig
            {
                TickRate = 10, DayLengthMinutes = 1f,
                Progression = new ProgressionDefinition { Ranks = ProgressionDefinition.GameRanks() },
                Gates = new[] { gate },
                Materials = new[] { "iron", "steel", "starmetal", "goblin-trinket" }.Select(id => new MaterialDefinition { Id = id, Name = id, Tier = "E" }).ToArray(),
            };
        }

        private static SimulationWorld WorldInGate(params PlayerId[] players)
        {
            var world = new SimulationWorld(Config());
            foreach (var id in players) world.AddPlayer(id, Vec3.Zero);
            world.StartGate("mine");
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            var vein = world.GateVeins().Single().Position;
            foreach (var id in players) world.PlacePlayer(id, vein);
            return world;
        }

        private static void Mine(SimulationWorld world, PlayerId who) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [who] = new PlayerCommand(0f, 0f, action: PlayerAction.Mine()) });

        private static void Wait(SimulationWorld world, int ticks)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());
        }

        [Test]
        public void AVeinGivesTheGatesOreOncePerGameDayPerHunter()
        {
            var world = WorldInGate(A, B);
            Mine(world, A);
            Assert.That(world.MaterialCount(A, "steel"), Is.InRange(2, 4), "a C-rank gate gives steel");
            var had = world.MaterialCount(A, "steel");

            Mine(world, A);
            Assert.That(world.MaterialCount(A, "steel"), Is.EqualTo(had), "worked out for A");
            Mine(world, B);
            Assert.That(world.MaterialCount(B, "steel"), Is.InRange(2, 4), "but not for B");

            Wait(world, 610);
            Mine(world, A);
            Assert.That(world.MaterialCount(A, "steel"), Is.GreaterThan(had), "refilled a day later");
        }

        [Test]
        public void AVeinStaysWorkedOutAcrossRunsOfTheGate()
        {
            var world = WorldInGate(A);
            Mine(world, A);
            var had = world.MaterialCount(A, "steel");
            Wait(world, 3);
            var again = new SimulationWorld(Config());
            again.AddPlayer(A, Vec3.Zero, world.CaptureCharacter(A)); // a new run: the hunter's own record carries when each vein was mined
            again.SetWorldTime(world.Day, world.TickOfDay);
            world = again;
            world.StartGate("mine");
            Wait(world, 2);
            world.PlacePlayer(A, world.GateVeins().Single().Position);

            Mine(world, A);

            Assert.That(world.MaterialCount(A, "steel"), Is.EqualTo(had));
        }

        [Test]
        public void ARaceDropsItsMaterialAboutOneKillInFour()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, Vec3.Zero);
            var drops = 0;
            const int kills = 400;
            for (var i = 0; i < kills; i++)
            {
                var enemy = world.SpawnEnemy(Grunt(), new Vec3(1f, 0f, 0f));
                world.DamageEnemy(enemy, A, 1000);
                world.Step(new Dictionary<PlayerId, PlayerCommand>());
            }
            drops = world.MaterialCount(A, "goblin-trinket");

            Assert.That(drops, Is.InRange(kills / 4 - 35, kills / 4 + 35), "about 1 in 4");
        }

        [Test]
        public void ABossDropsThreeToFive()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, Vec3.Zero);
            var boss = world.SpawnEnemy(Grunt(boss: true), new Vec3(1f, 0f, 0f));
            world.DamageEnemy(boss, A, 1000);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            Assert.That(world.MaterialCount(A, "goblin-trinket"), Is.InRange(3, 5));
        }
    }
}
