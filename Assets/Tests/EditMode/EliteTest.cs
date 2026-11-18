using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Elites (ticket 68): a named, tougher version of an ordinary enemy. It is data (which enemy, a name, health,
    /// damage and size multipliers, bonus XP and loot); a gate says how likely one is and how many can appear. It fights
    /// as its base does, scales with the party like any enemy, and travels in snapshots.
    /// </summary>
    public class EliteTest
    {
        private static readonly PlayerId P1 = new PlayerId(1);
        private static readonly PlayerId P2 = new PlayerId(2);
        private static readonly PlayerCommand Swing = new PlayerCommand(0f, 0f, lightAttack: true, aimYawDegrees: 0f);

        private static ModifierDefinition Fang() => new ModifierDefinition
        {
            Id = "grimfangs-fang", Name = "Grimfang's Fang", AppliesToTag = "fire", DamagePercent = 10, SellValue = 50,
        };

        /// <summary>A plain enemy that stands still, so tests can hit it and be hit by it.</summary>
        private static EnemyDefinition Wolf() => new EnemyDefinition
        {
            Name = "Dire Wolf", MaxHealth = 20, MoveSpeed = 0f, AttackDamage = 10, AttackRange = 1.6f, AttackWindupSeconds = 0.2f,
            AttackCooldownSeconds = 10f, XpReward = 30, Height = 1f,
        };

        private static EliteDefinition Grimfang(EnemyDefinition wolf) => new EliteDefinition
        {
            Id = "grimfang", Name = "Grimfang, Pack Leader", BasedOn = wolf,
            HealthPercent = 300, DamagePercent = 150, SizePercent = 140, BonusXp = 60, Loot = { Fang() },
        };

        /// <summary>One empty entrance, then a room of <paramref name="wolves"/> wolves.</summary>
        private static SimulationConfig Config(out EnemyDefinition wolf, out EliteDefinition elite, int chance = 100, int max = 1, int wolves = 4)
        {
            wolf = Wolf();
            elite = Grimfang(wolf);
            var den = new RoomDefinition { Width = 30f, Length = 30f };
            for (var i = 0; i < wolves; i++) den.Spawns.Add(new RoomSpawn(wolf, new Vec3(-12f + i * 24f / Math.Max(1, wolves - 1), 0f, 10f)));
            var gate = new GateDefinition
            {
                Id = "den", Name = "Den", EliteChancePercent = chance, MaxElites = max,
                Rooms = { new RoomDefinition { Width = 10f, Length = 10f }, den, new RoomDefinition { Width = 30f, Length = 30f, Spawns = { new RoomSpawn(wolf, new Vec3(0f, 0f, 10f)) } } },
            };
            gate.Elites.Add(elite);
            return new SimulationConfig
            {
                TickRate = 60, PlayerMaxHealth = 1000, Gates = new[] { gate }, Elites = new[] { elite },
                PartyScaling = new PartyScalingDefinition { Small = new PartyTier { HealthPercent = 160, DamagePercent = 115, SpawnPercent = 100 } },
                Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 1000, 1000, 1000, 1000, 1000, 1000, 1000, 1000, 1000 } },
            };
        }

        private static List<SimulationEvent> Step(SimulationWorld world, int ticks = 1, PlayerCommand? command = null)
        {
            var all = new List<SimulationEvent>();
            for (var i = 0; i < ticks; i++)
            {
                var commands = new Dictionary<PlayerId, PlayerCommand>();
                foreach (var id in world.PlayerIds) commands[id] = id == P1 && command.HasValue ? command.Value : PlayerCommand.None;
                world.Step(commands);
                all.AddRange(world.Events);
            }
            return all;
        }

        /// <summary>A gate run with <paramref name="players"/> players, <paramref name="wait"/> ticks in, then into room <paramref name="room"/>.</summary>
        private static List<EnemyState> Enter(SimulationWorld world, int room)
        {
            var before = world.EnemyIds.ToList();
            world.PlacePlayer(P1, world.Gate.Layout.Rooms[room].Centre + new Vec3(0f, 0f, -12f));
            Step(world);
            return world.EnemyIds.Except(before).Select(world.GetEnemy).ToList();
        }

        private static SimulationWorld Run(SimulationConfig config, int players = 1, int wait = 0)
        {
            var world = new SimulationWorld(config);
            world.AddPlayer(P1, Vec3.Zero);
            if (players > 1) world.AddPlayer(P2, Vec3.Zero);
            world.StartGate("den");
            Step(world, 1 + wait);
            return world;
        }

        // --- Stats --------------------------------------------------------------------------------

        [Test]
        public void AnEliteIsItsBaseEnemyWithItsNameAndMultipliers()
        {
            var wolf = Wolf();
            wolf.Skirmisher = new SkirmisherDefinition();
            var enemy = Grimfang(wolf).Enemy;

            Assert.That(enemy.Name, Is.EqualTo("Grimfang, Pack Leader"));
            Assert.That(enemy.MaxHealth, Is.EqualTo(60), "300% of 20");
            Assert.That(enemy.AttackDamage, Is.EqualTo(15), "150% of 10");
            Assert.That(enemy.Height, Is.EqualTo(1.4f).Within(1e-4f), "140% as tall");
            Assert.That(enemy.XpReward, Is.EqualTo(90), "the wolf's 30 and 60 more");
            Assert.That(enemy.Skirmisher, Is.SameAs(wolf.Skirmisher), "it fights as its base does");
            Assert.That(enemy.MoveSpeed, Is.EqualTo(wolf.MoveSpeed));
            Assert.That(enemy.Elite.Id, Is.EqualTo("grimfang"));
            Assert.That(Grimfang(wolf).Enemy, Is.Not.SameAs(enemy), "each elite makes its own");
            var elite = Grimfang(wolf);
            Assert.That(elite.Enemy, Is.SameAs(elite.Enemy), "one definition per elite, shared by every spawn");
        }

        [Test]
        public void ItHitsHarderAndIsWorthBonusXpAndLootForEveryone()
        {
            var world = Run(Config(out _, out _, max: 1, wolves: 1), players: 2);
            var elite = Enter(world, 1).Single();
            Assert.That(elite.IsElite, Is.True);

            // The two-player tier: 160% health and 115% damage on top of the elite's own.
            Assert.That(elite.MaxHealth, Is.EqualTo(96), "60 for the elite, scaled 160% for the party");
            world.PlacePlayer(P1, elite.Position + new Vec3(0f, 0f, -1f));
            world.PlacePlayer(P2, elite.Position + new Vec3(15f, 0f, 0f)); // out of its reach, in the same room
            var bite = Step(world, 30).OfType<PlayerDamaged>().First();
            Assert.That(bite.Amount, Is.EqualTo(17), "15 for the elite, scaled 115% for the party");

            var events = new List<SimulationEvent>();
            for (var i = 0; i < 2000 && world.GetEnemy(elite.Id).Health > 0; i++)
            {
                world.RestoreHealth(P1);
                events.AddRange(Step(world, 1, Swing));
            }
            Assert.That(world.GetEnemy(elite.Id).IsDefeated, Is.True, "the swings bring it down");

            var xp = events.OfType<XpGained>().Where(x => x.Source == elite.Id).ToList();
            Assert.That(xp.Select(x => (x.Player, x.Amount)), Is.EquivalentTo(new[] { (P1, 90), (P2, 90) }), "base XP and bonus, to everyone");
            var loot = events.OfType<GateRewardGranted>().ToList();
            Assert.That(loot.Select(l => l.Player), Is.EquivalentTo(new[] { P1, P2 }), "each player present draws from its loot");
            Assert.That(loot, Is.All.Matches<GateRewardGranted>(l => l.Source == elite.Id && l.Reward.Id == "grimfangs-fang" && !l.IsDuplicate));
            Assert.That(world.GetPlayer(P1).ActiveModifiers.Select(m => m.Id), Has.Member("grimfangs-fang"));
            Assert.That(world.LootById("grimfangs-fang"), Is.Not.Null, "an elite's drops can be sold like a gate's");
            Assert.That(world.Gate.IsCleared, Is.False, "an elite's loot is not the clear reward");
        }

        [Test]
        public void AnOrdinaryEnemyDropsNothing()
        {
            var world = Run(Config(out _, out _, chance: 0, wolves: 1));
            var wolf = Enter(world, 1).Single();
            Assert.That(wolf.IsElite, Is.False);
            world.PlacePlayer(P1, wolf.Position + new Vec3(0f, 0f, -1f));
            var events = new List<SimulationEvent>();
            for (var i = 0; i < 2000 && world.GetEnemy(wolf.Id).Health > 0; i++)
            {
                world.RestoreHealth(P1);
                events.AddRange(Step(world, 1, Swing));
            }
            Assert.That(events.OfType<XpGained>().Single().Amount, Is.EqualTo(30));
            Assert.That(events.OfType<GateRewardGranted>(), Is.Empty);
        }

        // --- Spawn odds ---------------------------------------------------------------------------

        [Test]
        public void ACertainChanceMakesEliteUpToTheGatesLimit()
        {
            var world = Run(Config(out var wolf, out var elite, chance: 100, max: 2, wolves: 4));
            var room = Enter(world, 1);

            Assert.That(room.Select(e => e.Definition), Is.EqualTo(new[] { elite.Enemy, elite.Enemy, wolf, wolf }), "the first two, then the limit");
            Assert.That(Enter(world, 2).Single().Definition, Is.SameAs(wolf), "the limit is for the whole attempt");
        }

        [Test]
        public void NoChanceOrNoEliteVersionMeansNoElites()
        {
            var none = Run(Config(out _, out _, chance: 0, max: 5));
            Assert.That(Enter(none, 1).Where(e => e.IsElite), Is.Empty);

            var config = Config(out _, out var elite, chance: 100, max: 5);
            elite.BasedOn = new EnemyDefinition { Name = "Somebody else" }; // an elite of an enemy this gate does not have
            var other = Run(config);
            Assert.That(Enter(other, 1).Where(e => e.IsElite), Is.Empty);
        }

        [Test]
        public void TheChanceIsHowOftenASpawnIsTheElite()
        {
            var elites = 0;
            var spawns = 0;
            for (var wait = 0; wait < 40; wait++)
            {
                var world = Run(Config(out _, out _, chance: 25, max: 100, wolves: 10), wait: wait);
                var room = Enter(world, 1);
                spawns += room.Count;
                elites += room.Count(e => e.IsElite);
            }
            Assert.That(spawns, Is.EqualTo(400));
            Assert.That(elites, Is.InRange(70, 130), "about a quarter of 400");
        }

        [Test]
        public void TheSameTickRollsTheSameElitesOnEveryMachine()
        {
            List<bool> Roll() => Enter(Run(Config(out _, out _, chance: 40, max: 100, wolves: 10), wait: 7), 1).Select(e => e.IsElite).ToList();

            Assert.That(Roll(), Is.EqualTo(Roll()));
        }

        [Test]
        public void ARoomThatStartsOverGivesItsElitesBack()
        {
            var config = Config(out _, out _, chance: 100, max: 1, wolves: 2);
            var world = Run(config, players: 2);
            Assert.That(Enter(world, 1).Count(e => e.IsElite), Is.EqualTo(1));

            // A co-op wipe: the room starts over, and its elite may come again.
            world.DamagePlayerForTesting(P1, 100000);
            world.DamagePlayerForTesting(P2, 100000);
            Step(world, 60 * 4);
            Assert.That(Enter(world, 1).Count(e => e.IsElite), Is.EqualTo(1));
        }

        // --- Snapshots ----------------------------------------------------------------------------

        [Test]
        public void SnapshotsCarryTheEliteAndHowManyHaveAppeared()
        {
            var config = Config(out var wolf, out var elite, chance: 100, max: 1, wolves: 2);
            var world = Run(config);
            var room = Enter(world, 1);
            var grimfang = room.Single(e => e.IsElite);
            world.PlacePlayer(P1, grimfang.Position + new Vec3(0f, 0f, -1f));
            Step(world, 3, Swing);

            var copy = SimulationWorld.FromSnapshot(config, world.CaptureSnapshot());
            var restored = copy.GetEnemy(grimfang.Id);

            Assert.That(restored.IsElite, Is.True);
            Assert.That(restored.Definition.Elite, Is.SameAs(elite), "named by id, so it is this world's own elite (its loot, its look)");
            Assert.That(restored.Definition.Name, Is.EqualTo("Grimfang, Pack Leader"));
            Assert.That(restored.Definition.MaxHealth, Is.EqualTo(60));
            Assert.That(restored.Definition.AttackDamage, Is.EqualTo(15));
            Assert.That(restored.Definition.Height, Is.EqualTo(1.4f).Within(1e-4f));
            Assert.That(restored.Health, Is.EqualTo(world.GetEnemy(grimfang.Id).Health));
            Assert.That(copy.GetEnemy(room.First(e => !e.IsElite).Id).IsElite, Is.False);
            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()), "the same world");

            Assert.That(Enter(copy, 2).Single().Definition.Elite, Is.Null, "the restored run still knows its one elite has appeared");
        }

        [Test]
        public void ASnapshotNamingAnUnknownEliteIsRefused()
        {
            var config = Config(out _, out _, chance: 100);
            var world = Run(config);
            Enter(world, 1);
            var snapshot = world.CaptureSnapshot();

            var stranger = Config(out _, out var other, chance: 100);
            other.Id = "someone-else";
            var refused = Assert.Throws<ArgumentException>(() => SimulationWorld.FromSnapshot(stranger, snapshot));
            Assert.That(refused.InnerException, Is.TypeOf<FormatException>().And.Message.Contains("grimfang"));
        }

        [Test]
        public void TheLootEventCarriesItsSource()
        {
            var config = Config(out _, out _);
            var e = new GateRewardGranted(41, P1, config.Elites[0].Loot[0], false, new EnemyId(7));
            var back = (GateRewardGranted)SimulationEventCodec.Decode(SimulationEventCodec.Encode(new[] { e }), config).Single();
            Assert.That(back.Source, Is.EqualTo(new EnemyId(7)));
            var clear = (GateRewardGranted)SimulationEventCodec.Decode(SimulationEventCodec.Encode(new[] { new GateRewardGranted(41, P1, null) }), config).Single();
            Assert.That(clear.Source, Is.Null);
        }

        // --- Content rules ------------------------------------------------------------------------

        [Test]
        public void BadElitesAreRefused()
        {
            void Refused(Action<SimulationConfig, EliteDefinition> spoil, string what)
            {
                var config = Config(out _, out var elite);
                spoil(config, elite);
                Assert.Throws<ArgumentException>(() => new SimulationWorld(config), what);
            }

            Refused((_, e) => e.Name = "", "no name");
            Refused((_, e) => e.Id = "", "no id");
            Refused((_, e) => e.BasedOn = null, "based on nothing");
            Refused((_, e) => e.BasedOn = new EnemyDefinition { Name = "Boss", Boss = new BossDefinition() }, "a boss");
            Refused((_, e) => e.HealthPercent = 90, "weaker than its base");
            Refused((_, e) => e.BonusXp = -1, "negative XP");
            Refused((c, _) => c.Gates[0].EliteChancePercent = 101, "a chance over 100");
            Refused((c, _) => c.Gates[0].MaxElites = -1, "a negative limit");
            Refused((c, _) => c.Elites = Array.Empty<EliteDefinition>(), "a gate naming an elite not in the game");
            Refused((c, e) => c.Elites = new[] { e, Grimfang(e.BasedOn) }, "an id used twice");
        }
    }
}
