using System.Collections.Generic;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Aim up and down (ticket 140): projectiles fly along the aim's pitch; melee, cones and areas stay on the ground.</summary>
    public class AimPitchTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 Start = new Vec3(100f, 0f, 0f); // out of the town

        /// <summary>Flat ground, with a 4 m ledge from 8 m ahead (+Z) on.</summary>
        private sealed class LedgeGround : IGround
        {
            public float HeightAt(Vec3 p) => p.Z >= 8f ? 4f : 0f;
            public GroundKind KindAt(Vec3 p) => GroundKind.Walkable;
            public Vec3 Confine(Vec3 from, Vec3 to) => to;
            public float ReachAlong(Vec3 origin, Vec3 direction, float range) => range;
        }

        private static readonly SkillDefinition Bolt = new SkillDefinition
        {
            Id = "bolt", Name = "Bolt", Effect = SkillEffectKind.Projectile, Damage = 30, Range = 20f, Radius = 0.5f, ProjectileSpeed = 30f, CooldownSeconds = 1f,
        };

        private static readonly SkillDefinition Sweep = new SkillDefinition
        {
            Id = "sweep", Name = "Sweep", Effect = SkillEffectKind.Cone, Damage = 30, Range = 4f, ArcDegrees = 120f, CooldownSeconds = 1f,
        };

        private static SimulationWorld World(IGround ground = null)
        {
            var config = new SimulationConfig
            {
                TickRate = 60,
                Hub = new HubDefinition { Centre = Vec3.Zero },
                Overworld = new OverworldDefinition { TownRadius = 40f },
                Ground = ground,
                Skills = new[] { Bolt, Sweep },
                Gates = new[] { new GateDefinition { Id = "den", Name = "Den", Rooms = { new RoomDefinition() } } },
            };
            var world = new SimulationWorld(config);
            var record = new CharacterRecord { Level = 1 };
            record.KnownSkills.AddRange(new[] { "bolt", "sweep" });
            record.SkillBar[0] = "bolt";
            record.SkillBar[1] = "sweep";
            world.AddPlayer(P, Start, record);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        private static EnemyId Dummy(SimulationWorld world, Vec3 at) =>
            world.SpawnEnemy(new EnemyDefinition { Name = "Dummy", MaxHealth = 1000, MoveSpeed = 0f, AttackDamage = 0, AttackRange = 0f }, at);

        private static void Fire(SimulationWorld world, int slot, float pitchDegrees, int ticks = 40)
        {
            for (var i = 0; i < ticks; i++)
            {
                var command = i == 0 ? new PlayerCommand(0f, 0f, useSkillSlot: slot, aimYawDegrees: 0f, aimPitchDegrees: pitchDegrees)
                                     : new PlayerCommand(0f, 0f, aimYawDegrees: 0f, aimPitchDegrees: pitchDegrees);
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = command });
            }
        }

        [Test]
        public void AShotAimedUpHitsAnEnemyOnALedge()
        {
            var world = World(new LedgeGround());
            var enemy = Dummy(world, Start + new Vec3(0f, 0f, 10f));

            Fire(world, 0, 25f);

            Assert.That(world.GetEnemy(enemy).Health, Is.LessThan(1000));
        }

        [Test]
        public void ALevelShotMissesAnEnemyOnALedge()
        {
            var world = World(new LedgeGround());
            var enemy = Dummy(world, Start + new Vec3(0f, 0f, 10f));

            Fire(world, 0, 0f);

            Assert.That(world.GetEnemy(enemy).Health, Is.EqualTo(1000));
        }

        [Test]
        public void AShotAimedUpPassesOverAnEnemyOnTheFlat()
        {
            var world = World();
            var enemy = Dummy(world, Start + new Vec3(0f, 0f, 10f));

            Fire(world, 0, 40f);

            Assert.That(world.GetEnemy(enemy).Health, Is.EqualTo(1000), "over its head");
        }

        [Test]
        public void ALevelShotStillHitsAnEnemyOnTheFlat()
        {
            var world = World();
            var enemy = Dummy(world, Start + new Vec3(0f, 0f, 10f));

            Fire(world, 0, 0f);

            Assert.That(world.GetEnemy(enemy).Health, Is.LessThan(1000));
        }

        [Test]
        public void AConeIgnoresPitch()
        {
            var world = World();
            var enemy = Dummy(world, Start + new Vec3(0f, 0f, 2f));

            Fire(world, 1, 60f, ticks: 5);

            Assert.That(world.GetEnemy(enemy).Health, Is.LessThan(1000));
        }

        [Test]
        public void ThePitchGoesThroughTheWireAndIsKeptWithinTheLimit()
        {
            var command = new PlayerCommand(0f, 0f, aimYawDegrees: 90f, aimPitchDegrees: -30f);

            var (_, back) = Wire.ReadCommand(Wire.Command(1, command));

            Assert.That(back.AimPitch, Is.EqualTo(command.AimPitch));
            Assert.That(back.AimPitchDegrees, Is.EqualTo(-30f).Within(0.01f));
            Assert.That(new PlayerCommand(0f, 0f, aimYawDegrees: 0f, aimPitchDegrees: 300f).AimPitchDegrees, Is.EqualTo(PlayerCommand.MaxAimPitchDegrees).Within(0.01f));
            Assert.That(new PlayerCommand(0f, 0f, aimPitchDegrees: 30f).AimPitchDegrees, Is.Zero, "no aim, no pitch");
            Assert.That(command.WithAllocateStat(Stat.Luck).AimPitch, Is.EqualTo(command.AimPitch), "copies keep the pitch");
        }
    }
}
