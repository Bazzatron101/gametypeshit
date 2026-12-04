using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Pets (ticket 157, ADR 0033): taming a wild animal with its food, a gate's reward pet, choosing the pet out, levelling from nips, saves and snapshots.</summary>
    public class PetTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static readonly SkillDefinition Smash = new SkillDefinition
        {
            Id = "smash", Name = "Smash", Effect = SkillEffectKind.Cone, Damage = 5, Range = 4f, ArcDegrees = 160f,
            CooldownSeconds = 1f, Tags = new[] { "melee", "physical" },
        };

        private static SimulationConfig Config(int tamePercent = 100)
        {
            var overworld = new OverworldDefinition { LeakRadius = 10f };
            overworld.Gates.Add(new GateSite { GateId = "g1", Entrance = new Vec3(300f, 0f, 0f), Region = "greenmarch", KnownFromStart = true });
            return new SimulationConfig
            {
                KnowEverySkillAtStart = true, TickRate = 60, PlayerMaxHealth = 1000,
                SoftLockOn = new SoftLockOnDefinition { Enabled = false },
                Skills = new[] { Smash },
                Overworld = overworld,
                Hub = new HubDefinition { Centre = new Vec3(-80f, 0f, 0f), Width = 40f, Length = 30f },
                Gates = new[] { new GateDefinition { Id = "g1", Name = "g1", Rank = "E", Rooms = { new RoomDefinition() }, RewardPetId = "tasmanian-devil" } },
                Materials = new[] { new MaterialDefinition { Id = "wild-fennel", Name = "Wild fennel", Tier = "E", SellValue = 1, IsIngredient = true } },
                PetTameChancePercent = tamePercent, PetXpPerLevel = 1, PetNipDamage = 3,
            };
        }

        private static void Step(SimulationWorld world, PlayerAction action = default, int ticks = 1)
        {
            for (var i = 0; i < ticks; i++)
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = action.IsNone || i > 0 ? PlayerCommand.None : new PlayerCommand(0f, 0f, action: action) });
        }

        private static SimulationWorld Hunter(SimulationConfig config, Vec3? at = null, int fennel = 0)
        {
            var world = new SimulationWorld(config);
            world.AddPlayer(P, at ?? new Vec3(0f, 0f, 0f), new CharacterRecord { IsNew = true, Name = "Tester" });
            Step(world);
            if (fennel > 0) { world.GrantMaterial(P, "wild-fennel", fennel); Step(world); }
            return world;
        }

        [Test]
        public void EveryWildPetIsPlacedTheSameOnEveryMachine()
        {
            var a = new SimulationWorld(Config()).WildPets;
            var b = new SimulationWorld(Config()).WildPets;
            Assert.That(a.Count, Is.GreaterThan(0));
            Assert.That(a.Select(w => (w.Id, w.PetId, w.Position.X, w.Position.Z)), Is.EqualTo(b.Select(w => (w.Id, w.PetId, w.Position.X, w.Position.Z))));
        }

        [Test]
        public void OfferingTheRightFoodNearAWildPetTamesItAndUsesTheFood()
        {
            var config = Config();
            var wild = new SimulationWorld(config).WildPets.First(w => w.PetId == "kangaroo");
            var world = Hunter(config, wild.Position, fennel: 2);

            Step(world, PlayerAction.Tame(wild.Id));

            Assert.That(world.HasPet(P, "kangaroo"));
            Assert.That(world.GetPlayer(P).PetOut.Definition.Id, Is.EqualTo("kangaroo"), "the first pet comes out");
            Assert.That(world.GetPlayer(P).Materials["wild-fennel"], Is.EqualTo(1));
            Assert.That(world.Events.OfType<PetJoined>().Single().PetId, Is.EqualTo("kangaroo"));
        }

        [Test]
        public void WithoutFoodOrOutOfReachNothingHappens()
        {
            var config = Config();
            var wild = new SimulationWorld(config).WildPets.First(w => w.PetId == "kangaroo");
            var noFood = Hunter(config, wild.Position);
            Step(noFood, PlayerAction.Tame(wild.Id));
            Assert.That(noFood.HasPet(P, "kangaroo"), Is.False);

            var far = Hunter(config, new Vec3(0f, 0f, 0f), fennel: 1);
            Step(far, PlayerAction.Tame(wild.Id));
            Assert.That(far.HasPet(P, "kangaroo"), Is.False);
            Assert.That(far.GetPlayer(P).Materials["wild-fennel"], Is.EqualTo(1), "nothing was used");
        }

        [Test]
        public void ATameRollThatFailsUsesTheFoodAndCanBeTriedAgain()
        {
            var config = Config(tamePercent: 0);
            var wild = new SimulationWorld(config).WildPets.First(w => w.PetId == "kangaroo");
            var world = Hunter(config, wild.Position, fennel: 2);
            Step(world, PlayerAction.Tame(wild.Id));
            Assert.That(world.HasPet(P, "kangaroo"), Is.False);
            Assert.That(world.GetPlayer(P).Materials["wild-fennel"], Is.EqualTo(1));
        }

        [Test]
        public void ThePetOutCanBeChangedAndPutAway()
        {
            var world = Hunter(Config());
            world.GivePetAndSetOut(P, "kangaroo");
            world.GivePetAndSetOut(P, "wombat");

            Step(world, PlayerAction.SetPet("kangaroo"));
            Assert.That(world.GetPlayer(P).PetOut.Definition.Id, Is.EqualTo("kangaroo"));
            Step(world, PlayerAction.SetPet(null));
            Assert.That(world.GetPlayer(P).PetOut, Is.Null);
            Step(world, PlayerAction.SetPet("platypus"));
            Assert.That(world.GetPlayer(P).PetOut, Is.Null, "a pet the hunter does not have never comes out");
        }

        [Test]
        public void AGateRewardsItsPetOnce()
        {
            var world = Hunter(Config());
            Assert.That(world.HasPet(P, "tasmanian-devil"), Is.False);
            world.GivePetAndSetOut(P, "tasmanian-devil");
            world.GivePetAndSetOut(P, "tasmanian-devil");
            Assert.That(world.GetPlayer(P).Pets.Count(p => p.Definition.Id == "tasmanian-devil"), Is.EqualTo(1));
        }

        [Test]
        public void PetsNipTheFoeAndLevelUp()
        {
            var world = Hunter(Config());
            world.GivePetAndSetOut(P, "wombat");
            world.SpawnEnemy(new EnemyDefinition { Name = "Dummy", MaxHealth = 100000, MoveSpeed = 0f, StopDistance = 1f, AttackDamage = 0, AttackRange = 0f, XpReward = 0 }, new Vec3(0f, 0f, 2f));
            var events = new List<SimulationEvent>();
            for (var i = 0; i < 600; i++)
            {
                world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = i % 30 == 0 ? new PlayerCommand(0f, 0f, useSkillSlot: 0) : PlayerCommand.None });
                events.AddRange(world.Events);
            }
            Assert.That(world.GetPlayer(P).PetOut.Xp, Is.GreaterThan(0));
            Assert.That(world.GetPlayer(P).PetOut.Level, Is.GreaterThan(1));
            Assert.That(events.OfType<PetLeveledUp>().Any());
        }

        [Test]
        public void PetsSurviveASaveAndASnapshot()
        {
            var config = Config();
            var world = Hunter(config);
            world.GivePetAndSetOut(P, "kangaroo", xp: 3);
            world.GivePetAndSetOut(P, "koala", xp: 0);
            world.SetPetOut(P, "kangaroo");

            var record = world.CaptureCharacter(P);
            var loaded = new SimulationWorld(config);
            loaded.AddPlayer(P, Vec3.Zero, record);
            Assert.That(loaded.GetPlayer(P).Pets.Select(p => (p.Definition.Id, p.Xp)), Is.EquivalentTo(new[] { ("kangaroo", 3), ("koala", 0) }));
            Assert.That(loaded.GetPlayer(P).PetOut.Definition.Id, Is.EqualTo("kangaroo"));

            var copy = SimulationWorld.FromSnapshot(config, world.CaptureSnapshot());
            Assert.That(copy.GetPlayer(P).Pets.Select(p => p.Definition.Id), Is.EquivalentTo(new[] { "kangaroo", "koala" }));
            Assert.That(copy.GetPlayer(P).PetOut.Definition.Id, Is.EqualTo("kangaroo"));
        }

        [Test]
        public void AGateThatRewardsAPetTheGameLacksIsRefused()
        {
            var config = Config();
            config.Gates = new[] { new GateDefinition { Id = "g1", Name = "g1", Rank = "E", Rooms = { new RoomDefinition() }, RewardPetId = "dragon" } };
            Assert.Throws<System.ArgumentException>(() => new SimulationWorld(config));
        }
    }
}
