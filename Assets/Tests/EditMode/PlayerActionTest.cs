using System;
using System.Collections.Generic;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Ticket 147: what a player does at a store, chest, anvil or camp is a typed <see cref="PlayerAction"/>, not a line of text
    /// tried against every rule in turn.
    /// </summary>
    public class PlayerActionTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 ShopAt = new Vec3(5f, 0f, 5f);

        private static void Step(SimulationWorld world, PlayerAction action = default) =>
            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(0f, 0f, action: action) });

        /// <summary>
        /// Before ticket 147 a sale of an item called "drink" went to the potion rule, which came first in the line of tries:
        /// the hunter drank instead of selling. Now the kind says which it is.
        /// </summary>
        [Test]
        public void SellingAnItemCalledDrinkSellsItAndDrinkingDrinks()
        {
            var world = new SimulationWorld(new SimulationConfig
            {
                TickRate = 60,
                Materials = new[] { new MaterialDefinition { Id = "drink", Name = "Drink", Tier = "E", SellValue = 10 } },
                Potions = new[] { new PotionDefinition { Id = "mana-potion", Name = "Mana Potion", ManaPercent = 25, Price = 40 } },
                Shops = new[] { new ShopDefinition { Id = "guild", Name = "Guild", Position = ShopAt, Radius = 3f, SellPercent = 50 } },
            });
            world.AddPlayer(P, ShopAt);
            world.GrantMaterial(P, "drink", 2);
            world.GrantPotion(P, "mana-potion", 2);
            Step(world);

            Step(world, PlayerAction.Sell("drink"));
            Assert.That(world.MaterialCount(P, "drink"), Is.EqualTo(1), "one sold");
            Assert.That(world.GetPlayer(P).Gold, Is.EqualTo(5));
            Assert.That(world.GetPlayer(P).Potions["mana-potion"], Is.EqualTo(2), "and no potion drunk");

            Step(world, PlayerAction.Drink());
            Assert.That(world.GetPlayer(P).Potions["mana-potion"], Is.EqualTo(1), "a drink drinks");
            Assert.That(world.MaterialCount(P, "drink"), Is.EqualTo(1), "and sells nothing");
        }

        /// <summary>One of every kind, with every argument it uses, and the none.</summary>
        private static readonly PlayerAction[] OneOfEach =
        {
            PlayerAction.None,
            PlayerAction.Sell("frost"), PlayerAction.SellAll("wood"), PlayerAction.Buy("bread"), PlayerAction.Repair(2), PlayerAction.RepairAll(),
            PlayerAction.Drink(), PlayerAction.Mine(), PlayerAction.Gather(),
            PlayerAction.Store("hood"), PlayerAction.StoreAll("wood"), PlayerAction.Take("hood"), PlayerAction.TakeAll("wood"),
            PlayerAction.ReadScroll("scroll-zap"), PlayerAction.GiveScroll(new PlayerId(7), "scroll-zap"),
            PlayerAction.Fuse("scroll-fire", "scroll-ice", "iron"), PlayerAction.Cook("stew"), PlayerAction.LearnRecipe("roast"),
            PlayerAction.MealVote("vit@0"), PlayerAction.MealVote(null), PlayerAction.CampVote(true), PlayerAction.CampVote(false),
            PlayerAction.Craft("blade-recipe", 73), PlayerAction.Smith("blade-recipe", Rarity.Epic), PlayerAction.ReadPage("page-1"),
            PlayerAction.OpenChest(3, 1), PlayerAction.ChooseHorseCoat(4), PlayerAction.Tame("wild-1"), PlayerAction.SetPet("kangaroo"), PlayerAction.SideQuest("leak"), PlayerAction.Ferry("isles"), PlayerAction.BuyWare("iron-sword"),
        };

        [Test]
        public void EveryKindOfActionIsTheSameAfterTheWire()
        {
            var kinds = ((ActionKind[])Enum.GetValues(typeof(ActionKind))).ToList();
            Assert.That(OneOfEach.Select(a => a.Kind).Distinct(), Is.EquivalentTo(kinds), "every kind is covered here");
            Assert.That(kinds.Max(), Is.EqualTo(PlayerAction.LastKind), "and the host knows the last one");

            for (var i = 0; i < OneOfEach.Length; i++)
            {
                var sent = new PlayerCommand(0.5f, -0.25f, jump: true, action: OneOfEach[i]);
                var (sequence, received) = Wire.ReadCommand(Wire.Command(i + 1, sent));
                Assert.That(sequence, Is.EqualTo(i + 1));
                Assert.That(received.Action, Is.EqualTo(OneOfEach[i]), OneOfEach[i].ToString());
                Assert.That((received.MoveX, received.MoveZ, received.Jump), Is.EqualTo((0.5f, -0.25f, true)), "and the rest of the command with it");
            }
        }

        [Test]
        public void AnActionThisBuildDoesNotKnowIsAMalformedCommand()
        {
            var unknown = Wire.Command(1, new PlayerCommand(0f, 0f, action: new PlayerAction((ActionKind)200, "x")));
            Assert.Throws<FormatException>(() => Wire.ReadCommand(unknown));
        }

        [Test]
        public void ChangingOneThingOnACommandKeepsEverythingElse()
        {
            var command = new PlayerCommand(0.6f, 0.8f, lightAttack: true, sprint: true, aimYawDegrees: 90f, aimPitchDegrees: 20f, action: PlayerAction.Cook("stew"),
                equipGearId: "hood", chooseSpecialtyId: "spec", allocateStat: Stat.Strength);

            var moved = command.WithMove(3f, 4f);
            Assert.That((moved.MoveX, moved.MoveZ), Is.EqualTo((0.6f, 0.8f)), "a move is still at most 1 long");
            Assert.That(moved.WithAction(PlayerAction.None).Action.IsNone, Is.True);

            foreach (var changed in new[] { moved, command.WithAllocateStat(null), command.WithEquipGear(null), command.WithChooseSpecialty(null), command.WithAction(PlayerAction.Drink()) })
            {
                Assert.That(changed.LightAttack && changed.Sprint, Is.True);
                Assert.That(changed.AimYawDegrees, Is.EqualTo(command.AimYawDegrees));
                Assert.That(changed.AimPitchDegrees, Is.EqualTo(command.AimPitchDegrees));
            }
            Assert.That(command.WithAllocateStat(null).AllocateStat, Is.Null);
            Assert.That(command.WithEquipGear(null).EquipGearId, Is.Null);
            Assert.That(command.WithChooseSpecialty(null).ChooseSpecialtyId, Is.Null);
            Assert.That(command.WithAction(PlayerAction.Drink()).Action, Is.EqualTo(PlayerAction.Drink()));
            Assert.That(command.WithEquipGear(null).Action, Is.EqualTo(PlayerAction.Cook("stew")), "the action stays when something else changes");
        }
    }
}
