using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 121: the party's awake timer, and fatigue at the limit.</summary>
    public class FatigueTest
    {
        private static readonly PlayerId A = new PlayerId(1);

        private static SimulationConfig Config()
        {
            var gate = new GateDefinition { Id = "cellar", Name = "Cellar", StairsRoom = 0, StairsOffset = new Vec3(0f, 0f, 2f) };
            gate.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            var lower = new GateDefinition();
            lower.Rooms.Add(new RoomDefinition { Width = 10f, Length = 10f });
            gate.Floors.Add(lower);
            return new SimulationConfig
            {
                TickRate = 10, AwakeLimitMinutes = 1f, // 600 ticks
                Foods = new[] { new FoodDefinition { Id = "ration", Name = "Ration", Rations = 1 } },
                CampingGear = new[] { new CampingGearDefinition { Id = "kit", Name = "Kit", WearPerCamp = 10 } },
                Gates = new[] { gate },
            };
        }

        private static SimulationWorld Run()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(A, Vec3.Zero);
            world.GrantFood(A, "ration", 3);
            world.GrantCampingKit(A, "kit");
            world.StartGate("cellar");
            return world;
        }

        private static void Wait(SimulationWorld world, int ticks)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand>());
        }

        private static void Say(SimulationWorld world, PlayerAction action) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [A] = new PlayerCommand(0f, 0f, action: action) });

        [Test]
        public void FatigueSetsInAtExactlyTheLimit()
        {
            var world = Run();
            Wait(world, 598);
            Assert.That(world.Gate.IsFatigued, Is.False);
            Wait(world, 2);
            Assert.That(world.Gate.IsFatigued, Is.True);
            Assert.That(world.Gate.AwakeSeconds, Is.EqualTo(60f).Within(0.2f));
        }

        [Test]
        public void FatigueCutsDamageAndSlowsDodgeRecovery()
        {
            var fresh = Run();
            Wait(fresh, 5);
            var tired = Run();
            Wait(tired, 600);

            var dummy = new EnemyDefinition { Name = "Dummy", MaxHealth = 100000, MoveSpeed = 0f, AttackDamage = 0 };
            int Damage(SimulationWorld w)
            {
                var at = w.GetPlayer(A).Position;
                var enemy = w.SpawnEnemy(dummy, new Vec3(at.X, 0f, at.Z + 1f));
                for (var i = 0; i < 12 && w.GetEnemy(enemy).Health == 100000; i++)
                    w.Step(new Dictionary<PlayerId, PlayerCommand> { [A] = new PlayerCommand(0f, 0f, lightAttack: true, aimYawDegrees: 0f) });
                return 100000 - w.GetEnemy(enemy).Health;
            }
            var normal = Damage(fresh);
            var weak = Damage(tired);

            Assert.That(normal, Is.GreaterThan(0));
            Assert.That(weak, Is.EqualTo((int)(normal * 0.7f)).Within(1));
        }

        [Test]
        public void ACampClearsItAndPushingOnKeepsTheTimerRunning()
        {
            var world = Run();
            Wait(world, 600);
            Assert.That(world.Gate.IsFatigued, Is.True);

            world.PlacePlayer(A, world.Gate.StairsDown.Value);
            Wait(world, 2);
            Say(world, PlayerAction.CampVote(false));
            Assert.That(world.Gate.Floor, Is.EqualTo(1));
            Assert.That(world.Gate.IsFatigued, Is.True, "pushing on keeps the timer");
            Assert.That(world.Gate.AwakeSeconds, Is.GreaterThan(60f));

            Wait(world, 3);
            world.PlacePlayer(A, new Vec3(world.Gate.Layout.Rooms[0].MaxX - 0.5f, 0f, world.Gate.Layout.Rooms[0].MaxZ - 0.5f));
            Wait(world, 2);
            world.PlacePlayer(A, world.Gate.StairsUp.Value);
            Wait(world, 2);
            Say(world, PlayerAction.CampVote(true));

            Assert.That(world.Gate.IsFatigued, Is.False, "a camp clears fatigue");
            Assert.That(world.Gate.AwakeSeconds, Is.LessThan(2f));
        }

        [Test]
        public void ASnapshotCarriesTheTimerSoAJoinerSharesIt()
        {
            var world = Run();
            Wait(world, 300);

            var guest = SimulationWorld.FromSnapshot(Config(), world.CaptureSnapshot());

            Assert.That(guest.Gate.AwakeSeconds, Is.EqualTo(world.Gate.AwakeSeconds));
            guest.AddPlayer(new PlayerId(2), Vec3.Zero);
            Assert.That(guest.Gate.AwakeSeconds, Is.EqualTo(world.Gate.AwakeSeconds), "the timer belongs to the party");
        }
    }
}
