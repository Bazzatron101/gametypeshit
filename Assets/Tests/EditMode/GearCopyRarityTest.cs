using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>Rarity belongs to the copy (ticket 130, ADR 0029): a piece made at another tier has that tier's stats, and is kept, saved and sent by (piece, rarity).</summary>
    public class GearCopyRarityTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        private static GearDefinition Helm()
        {
            var gear = new GearDefinition { Id = "helm", Name = "Helm", Slot = GearSlot.Head, Rarity = Rarity.Rare, Tags = Array.Empty<string>(), SellValue = 140 };
            gear.StatBonuses.Add(new StatBonus(Stat.Vitality, 7)); // Rare is 140%: so 5 at Common
            gear.StatBonuses.Add(new StatBonus(Stat.Agility, -1));
            gear.Modifiers.Add(new ModifierDefinition { Id = "helm-edge", Name = "Edge", AppliesToTag = "fire", DamagePercent = 10 });
            return gear;
        }

        private static SimulationConfig Config() => new SimulationConfig
        {
            TickRate = 60,
            Progression = new ProgressionDefinition { LevelCap = 10, XpToNextLevel = new[] { 50, 100, 150, 200, 250, 300, 350, 400, 450 }, FreePointsPerLevel = 3, StartingStatValue = 10 },
            Gear = new[] { Helm() },
            RarityOdds = new RarityOddsDefinition(),
        };

        [Test]
        public void ACopyAtAnotherTierHasThatTiersStatsAndTheSameName()
        {
            var world = new SimulationWorld(Config());
            var piece = world.GearById("helm");

            var common = world.GearVariant(piece, Rarity.Common);
            var legendary = world.GearVariant(piece, Rarity.Legendary);

            Assert.That(common.Id, Is.EqualTo("helm#Common"));
            Assert.That(common.BaseId, Is.EqualTo("helm"));
            Assert.That(common.Rarity, Is.EqualTo(Rarity.Common));
            Assert.That(common.Name, Is.EqualTo("Helm"));
            Assert.That(common.BonusTo(Stat.Vitality), Is.EqualTo(5), "100/140 of 7");
            Assert.That(legendary.BonusTo(Stat.Vitality), Is.EqualTo(13), "260/140 of 7");
            Assert.That(common.BonusTo(Stat.Agility), Is.EqualTo(-1), "a minus never rounds away to nothing");
            Assert.That(common.Modifiers, Is.Empty, "the extra bonus belongs to its own tier and above");
            Assert.That(legendary.Modifiers.Count, Is.EqualTo(1));
            Assert.That(world.GearVariant(piece, Rarity.Rare), Is.SameAs(piece), "at its own tier it is the piece itself");
            Assert.That(world.GearById("helm#Common"), Is.SameAs(common), "one object per copy kind");
        }

        [Test]
        public void ACopyIsKeptWornSavedAndSentByItsRarity()
        {
            var config = Config();
            var world = new SimulationWorld(config);
            world.AddPlayer(P, Vec3.Zero);
            var legendary = world.GearVariant(world.GearById("helm"), Rarity.Legendary);
            world.GiveGear(P, legendary.Id, equip: true);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            Assert.That(world.GetPlayer(P).Worn[(int)GearSlot.Head].Rarity, Is.EqualTo(Rarity.Legendary));

            var saved = CharacterCodec.Decode(CharacterCodec.Encode(world.CaptureCharacter(P)));
            Assert.That(saved.Gear, Is.EqualTo(new[] { "helm#Legendary" }));
            var again = new SimulationWorld(config);
            again.AddPlayer(P, Vec3.Zero, saved);
            Assert.That(again.GetPlayer(P).Worn[(int)GearSlot.Head].Id, Is.EqualTo("helm#Legendary"));
            Assert.That(again.GetPlayer(P).Worn[(int)GearSlot.Head].Rarity, Is.EqualTo(Rarity.Legendary));

            var copy = SimulationWorld.FromSnapshot(config, world.CaptureSnapshot());
            Assert.That(copy.GetPlayer(P).Worn[(int)GearSlot.Head].Rarity, Is.EqualTo(Rarity.Legendary));
            Assert.That(copy.GetPlayer(P).Worn[(int)GearSlot.Head].BonusTo(Stat.Vitality), Is.EqualTo(13));
        }

        [Test]
        public void TheStatsOfACopyCountWhenWorn()
        {
            var world = new SimulationWorld(Config());
            world.AddPlayer(P, Vec3.Zero);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            var before = world.GetPlayer(P).MaxHealth;
            world.GiveGear(P, "helm#Common", equip: true);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());

            Assert.That(world.GetPlayer(P).MaxHealth, Is.EqualTo(before + 5 * 10), "+5 Vitality at 10 health each");
        }

        [Test]
        public void ANameThatIsNotACopyOrAnUnknownPieceIsNothing()
        {
            var world = new SimulationWorld(Config());
            Assert.That(world.GearById("helm#Mythic"), Is.Null);
            Assert.That(world.GearById("nothing#Epic"), Is.Null);
            Assert.That(world.GearById("helm#Rare"), Is.Null, "its own tier has no # name");
        }
    }
}
