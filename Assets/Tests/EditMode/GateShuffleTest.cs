using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>Shuffled farming gates (ticket 78): a new layout from the same pieces every run, the same everywhere for one seed, always passing the content check.</summary>
    public class GateShuffleTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 HubCentre = new Vec3(0f, 0f, -60f);

        private static EnemyDefinition Grunt() => new EnemyDefinition { Name = "Grunt", MaxHealth = 20, MoveSpeed = 0f, AttackDamage = 0, XpReward = 5 };

        private static EnemyDefinition Chief() => new EnemyDefinition
        {
            Name = "Chief", MaxHealth = 50, MoveSpeed = 0f, AttackDamage = 0,
            Boss = new BossDefinition { Attacks = { new BossAttackDefinition { Kind = BossAttackKind.Slam, Damage = 1, WindupSeconds = 1f, CooldownSeconds = 2f, Radius = 1f } } },
        };

        private static RoomDefinition Room(float w, float l, RoomShape shape = RoomShape.Rectangle, params RoomPart[] parts)
        {
            var room = new RoomDefinition { Width = w, Length = l, Shape = shape };
            room.Parts.AddRange(parts);
            room.Spawns.Add(new RoomSpawn(Grunt(), Vec3.Zero));
            return room;
        }

        private static GateDefinition Template(int minRooms = 4, int maxRooms = 7, int branches = 2)
        {
            var gate = new GateDefinition { Id = "farm", Name = "Farm", Rank = "E" };
            gate.RewardPool.Add(new ModifierDefinition { Id = "ember", Name = "ember", AppliesToTag = "fire", DamagePercent = 10, SellValue = 100 });
            var entrance = new RoomDefinition { Width = 10f, Length = 10f, HasCheckpoint = true };
            var boss = new RoomDefinition { Width = 12f, Length = 12f };
            boss.Spawns.Add(new RoomSpawn(Chief(), Vec3.Zero));
            gate.Shuffle = new ShuffleDefinition { Entrance = entrance, Boss = boss, MinRooms = minRooms, MaxRooms = maxRooms, MaxBranches = branches, CheckpointEvery = 3 };
            gate.Shuffle.Pool.Add(Room(10f, 10f));
            gate.Shuffle.Pool.Add(Room(16f, 16f, RoomShape.Parts, new RoomPart { Offset = new Vec3(0f, -4f, 0f), Width = 16f, Length = 8f }, new RoomPart { Offset = new Vec3(-4f, 4f, 0f), Width = 8f, Length = 8f }));
            gate.Shuffle.Pool.Add(Room(14f, 14f, RoomShape.Round));
            gate.Shuffle.Pool.Add(Room(8f, 14f));
            return gate;
        }

        private static string Signature(GateDefinition gate) =>
            string.Join("|", gate.Rooms.Select(r => $"{r.Width}x{r.Length}{r.Shape}{(r.HasCheckpoint ? "c" : "")}{(r.IsSideRoom ? "s" : "")}")) + "/" +
            string.Join("|", gate.Doorways.Select(d => $"{d.From}{d.Side}{d.To}"));

        [Test]
        public void TheSameSeedGivesTheSameLayoutEveryTime()
        {
            var template = Template();

            foreach (var seed in new uint[] { 1, 7, 12345, 99999 })
                Assert.That(Signature(template.Rolled(seed)), Is.EqualTo(Signature(template.Rolled(seed))), $"seed {seed}");
        }

        [Test]
        public void DifferentSeedsGiveDifferentLayouts()
        {
            var template = Template();

            var layouts = Enumerable.Range(1, 60).Select(s => Signature(template.Rolled((uint)s))).Distinct().ToList();

            Assert.That(layouts.Count, Is.GreaterThan(15), "a new layout almost every run");
        }

        [Test]
        public void EveryRolledLayoutPassesTheContentCheckAndKeepsTheRules()
        {
            var template = Template();

            for (uint seed = 1; seed <= 400; seed++)
            {
                var rolled = template.Rolled(seed);
                Assert.That(GateCheck.Problems(rolled), Is.Empty, $"seed {seed}");
                var layout = new GateLayout(rolled);
                Assert.That(rolled.Rooms.Count, Is.InRange(3, 7), $"seed {seed}: room count");
                var boss = rolled.Rooms.FindIndex(r => r.Spawns.Any(s => s.Enemy.Boss != null));
                Assert.That(layout.DoorwayCount(boss), Is.EqualTo(1), $"seed {seed}: the boss room is at an end");
                Assert.That(rolled.Rooms.Where(r => r.IsSideRoom).Count(), Is.LessThanOrEqualTo(2));
                Assert.That(rolled.Rooms.Any(r => r.HasCheckpoint), Is.True, $"seed {seed}: a checkpoint");
                Assert.That(layout.Steps.All(s => s >= 0), Is.True, $"seed {seed}: every room can be reached");
                Assert.That(rolled.Id, Is.EqualTo("farm"));
                Assert.That(rolled.RewardPool.Select(r => r.Id), Is.EqualTo(new[] { "ember" }), "its rewards and rank carry over");
                Assert.That(rolled.Shuffle, Is.Null, "a run does not roll again");
            }
        }

        [Test]
        public void TheEnemiesOfTheDrawnRoomsComeAlongSoPartyScalingAndASoloRunStillHold()
        {
            var rolled = Template().Rolled(5);

            Assert.That(rolled.Rooms.Sum(r => r.Spawns.Count), Is.GreaterThanOrEqualTo(rolled.Rooms.Count - 1), "each pool room brought its grunt, and the boss room its chief");
            Assert.That(rolled.HasBoss, Is.True);
        }

        [Test]
        public void AFixedGateIsItsOwnLayout()
        {
            var fixedGate = new GateDefinition { Id = "story", Name = "Story" };
            fixedGate.Rooms.Add(new RoomDefinition());

            Assert.That(fixedGate.Rolled(42), Is.SameAs(fixedGate));
        }

        private static SimulationConfig Config(GateDefinition gate) => new SimulationConfig
        {
            TickRate = 60,
            Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
            Hub = new HubDefinition { Centre = HubCentre, Width = 30f, Length = 20f },
            Gates = new[] { gate },
        };

        [Test]
        public void EachRunOfAShuffledGateGetsANewLayout()
        {
            var world = new SimulationWorld(Config(Template()));
            world.AddPlayer(P, HubCentre);
            var layouts = new List<string>();

            for (var run = 0; run < 8; run++)
            {
                world.StartGate("farm");
                world.Step(new Dictionary<PlayerId, PlayerCommand>());
                layouts.Add(Signature(world.Gate.Definition));
                world.LeaveGate();
                world.Step(new Dictionary<PlayerId, PlayerCommand>());
            }

            Assert.That(layouts.Distinct().Count(), Is.GreaterThan(3), "a new layout nearly every run");
        }

        [Test]
        public void AGuestBuildsTheHostsLayoutFromTheSnapshotEvenMidRun()
        {
            var config = Config(Template());
            var host = new SimulationWorld(config);
            host.AddPlayer(P, HubCentre);
            for (var i = 0; i < 3; i++) { host.StartGate("farm"); host.Step(new Dictionary<PlayerId, PlayerCommand>()); host.LeaveGate(); host.Step(new Dictionary<PlayerId, PlayerCommand>()); }
            host.StartGate("farm");
            for (var i = 0; i < 90; i++) host.Step(new Dictionary<PlayerId, PlayerCommand>()); // some way into the run

            var guest = SimulationWorld.FromSnapshot(Config(Template()), host.CaptureSnapshot());

            Assert.That(guest.HasGate, Is.True);
            Assert.That(Signature(guest.Gate.Definition), Is.EqualTo(Signature(host.Gate.Definition)), "the guest has the host's layout");
            for (var i = 0; i < 30; i++) { host.Step(new Dictionary<PlayerId, PlayerCommand>()); guest.Step(new Dictionary<PlayerId, PlayerCommand>()); }
            Assert.That(guest.CaptureSnapshot(), Is.EqualTo(host.CaptureSnapshot()), "and stays in step with it");
        }

        [Test]
        public void ASeedAnAssetGateGivesComesFromItsPiecesAndTheOwnRoomListIsASample()
        {
            RoomPieceAsset Piece(float w, float l, bool checkpoint = false)
            {
                var piece = ScriptableObject.CreateInstance<RoomPieceAsset>();
                piece.Set(w, l, checkpoint);
                return piece;
            }
            var asset = ScriptableObject.CreateInstance<GateDefinitionAsset>();
            asset.SetShuffle(new GateDefinitionAsset.RoomEntry(Piece(10f, 10f, true)), new GateDefinitionAsset.RoomEntry(Piece(12f, 12f)),
                new[] { new GateDefinitionAsset.RoomEntry(Piece(10f, 10f)), new GateDefinitionAsset.RoomEntry(Piece(14f, 8f)) }, 4, 6, 1, 3);

            var definition = asset.ToDefinition(new Dictionary<ScriptableObject, EnemyDefinition>());

            Assert.That(asset.Shuffled, Is.True);
            Assert.That(definition.Shuffle, Is.Not.Null);
            Assert.That(definition.Shuffle.Pool.Count, Is.EqualTo(2));
            Assert.That(definition.Rooms.Count, Is.InRange(3, 6), "a sample layout for the board and the checks");
            Assert.That(GateCheck.Problems(definition), Is.Empty);
            Assert.That(Signature(definition.Rolled(9)), Is.EqualTo(Signature(definition.Rolled(9))));
            Object.DestroyImmediate(asset);
        }
    }
}
