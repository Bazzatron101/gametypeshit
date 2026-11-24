using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Enemy races (ticket 63). A race is a family of enemies with a shared look and shared weaknesses: each race
    /// takes more or less damage from hits with certain tags (Goblins from holy light, Beasts from fire). An enemy
    /// with no race (a raid's crystal) takes every hit as it is. Races travel with their enemies in snapshots.
    /// </summary>
    public class RaceTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static RaceDefinition Goblins() => new RaceDefinition
        {
            Id = "goblins", Name = "Goblins", ColorR = 0.36f, ColorG = 0.58f, ColorB = 0.24f, BodyHeight = 0.9f,
            TagDamage = { new RaceTagDamage(SkillTags.Holy, 150) },
        };

        private static EnemyDefinition Dummy(RaceDefinition race) => new EnemyDefinition
        {
            Name = race?.Name ?? "Crystal", MaxHealth = 100000, MoveSpeed = 0f, AttackDamage = 0, AttackRange = 0f, XpReward = 0, Race = race,
        };

        /// <summary>A burst all round the player, with the given tags.</summary>
        private static SkillDefinition Burst(params string[] tags) => new SkillDefinition
        {
            Id = "burst", Name = "Burst", Effect = SkillEffectKind.Area, Damage = 40, Radius = 4f, CooldownSeconds = 0.1f,
            ScalingStat = Stat.Intelligence, Tags = tags,
        };

        private static SimulationConfig Config(SkillDefinition skill) => new SimulationConfig { KnowEverySkillAtStart = true, TickRate = 60, Skills = new[] { skill } };

        /// <summary>One burst hitting a raceless enemy and one of <paramref name="race"/> side by side: what each took.</summary>
        private static (DamageDealt plain, DamageDealt raced) BurstBoth(RaceDefinition race, params string[] tags)
        {
            var world = new SimulationWorld(Config(Burst(tags)));
            world.AddPlayer(P, Vec3.Zero);
            var plain = world.SpawnEnemy(Dummy(null), new Vec3(-1.5f, 0f, 0f));
            var raced = world.SpawnEnemy(Dummy(race), new Vec3(1.5f, 0f, 0f));
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(0f, 0f, useSkillSlot: 0) });
            var hits = world.Events.OfType<DamageDealt>().ToList();
            return (hits.Single(h => h.Target == plain), hits.Single(h => h.Target == raced));
        }

        [Test]
        public void GoblinsTakeHalfAsMuchAgainFromHolyLight()
        {
            var (plain, goblin) = BurstBoth(Goblins(), SkillTags.Magic, SkillTags.Holy);

            Assert.That(plain.RacePercent, Is.EqualTo(100), "no race: the usual damage");
            Assert.That(goblin.RacePercent, Is.EqualTo(150));
            Assert.That(goblin.Amount, Is.EqualTo((plain.Amount * 150 + 50) / 100));
            Assert.That(goblin.IsStrongAgainstRace, Is.True, "so the damage number can say so");
            Assert.That(plain.IsStrongAgainstRace, Is.False);
        }

        [Test]
        public void HitsWithoutTheTagDoTheUsualDamage()
        {
            var (plain, goblin) = BurstBoth(Goblins(), SkillTags.Magic, SkillTags.Fire);

            Assert.That(goblin.Amount, Is.EqualTo(plain.Amount));
            Assert.That(goblin.RacePercent, Is.EqualTo(100));
        }

        [Test]
        public void ARaceCanResistATagAndSeveralTagsOnOneHitMultiply()
        {
            var race = new RaceDefinition { Id = "warded", Name = "Warded", TagDamage = { new RaceTagDamage(SkillTags.Magic, 50), new RaceTagDamage(SkillTags.Fire, 150) } };

            var (plain, warded) = BurstBoth(race, SkillTags.Magic, SkillTags.Fire);

            Assert.That(warded.RacePercent, Is.EqualTo(75), "half, then half as much again");
            Assert.That(warded.Amount, Is.EqualTo((plain.Amount * 75 + 50) / 100));
            Assert.That(warded.IsStrongAgainstRace, Is.False);
        }

        [Test]
        public void TagsMatchWhateverTheirCase()
        {
            Assert.That(Goblins().DamagePercentFor(new[] { "HOLY" }), Is.EqualTo(150));
            Assert.That(Goblins().DamagePercentFor(null), Is.EqualTo(100), "a plain light or heavy attack has no tags");
        }

        [Test]
        public void APlainAttackHasNoTagsSoNoRaceChangesIt()
        {
            var world = new SimulationWorld(new SimulationConfig { KnowEverySkillAtStart = true, TickRate = 60 });
            world.AddPlayer(P, Vec3.Zero);
            var goblin = world.SpawnEnemy(Dummy(Goblins()), new Vec3(0f, 0f, 1f));
            world.DamageEnemy(goblin, P, 40);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            Assert.That(world.Events.OfType<DamageDealt>().Single().Amount, Is.EqualTo(40));
        }

        [Test]
        public void ARaceTravelsWithItsEnemiesInSnapshots()
        {
            var config = Config(Burst(SkillTags.Holy));
            var world = new SimulationWorld(config);
            world.AddPlayer(P, Vec3.Zero);
            var goblin = world.SpawnEnemy(Dummy(Goblins()), new Vec3(1.5f, 0f, 0f));
            var crystal = world.SpawnEnemy(Dummy(null), new Vec3(-1.5f, 0f, 0f));

            var copy = SimulationWorld.FromSnapshot(Config(Burst(SkillTags.Holy)), world.CaptureSnapshot());

            var race = copy.GetEnemy(goblin).Definition.Race;
            Assert.That(race, Is.Not.Null);
            Assert.That((race.Id, race.Name, race.ColorG, race.BodyHeight), Is.EqualTo(("goblins", "Goblins", 0.58f, 0.9f)));
            Assert.That(race.TagDamage.Single(), Is.EqualTo(new RaceTagDamage(SkillTags.Holy, 150)));
            Assert.That(copy.GetEnemy(crystal).Definition.Race, Is.Null, "no race stays no race");

            var burst = new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(0f, 0f, useSkillSlot: 0) };
            world.Step(burst);
            copy.Step(burst);
            Assert.That(copy.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount, d.RacePercent)),
                Is.EqualTo(world.Events.OfType<DamageDealt>().Select(d => (d.Target, d.Amount, d.RacePercent))), "and hits it the same on a guest");
            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()));
        }

        // --- The content check -------------------------------------------------------------------

        private static SimulationConfig GateWith(RaceDefinition race) => new SimulationConfig
        { KnowEverySkillAtStart = true,
            TickRate = 60,
            Gates = new[]
            {
                new GateDefinition { Id = "g", Name = "g", Rooms = { new RoomDefinition { Width = 10f, Length = 10f, Spawns = { new RoomSpawn(Dummy(race), Vec3.Zero) } } } },
            },
        };

        [Test]
        public void ARaceMayOnlyNameKnownTags()
        {
            var race = Goblins();
            race.TagDamage.Add(new RaceTagDamage("unholy", 200));

            var e = Assert.Throws<ArgumentException>(() => new SimulationWorld(GateWith(race)));
            Assert.That(e.Message, Does.Contain("unholy"));
        }

        [Test]
        public void ARaceCannotTakeLessThanNothing()
        {
            var race = new RaceDefinition { Id = "odd", Name = "Odd", TagDamage = { new RaceTagDamage(SkillTags.Fire, -10) } };

            Assert.Throws<ArgumentException>(() => new SimulationWorld(GateWith(race)));
        }

        [Test]
        public void ARaceNeedsAnId()
        {
            var race = Goblins();
            race.Id = "";

            Assert.Throws<ArgumentException>(() => new SimulationWorld(GateWith(race)));
        }

        [Test]
        public void GoblinsAndARacelessEnemyPassTheCheck()
        {
            Assert.DoesNotThrow(() => new SimulationWorld(GateWith(Goblins())));
            Assert.DoesNotThrow(() => new SimulationWorld(GateWith(null)));
        }
    }
}
