using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Content validation. The game's single content list (GameContent) loads into a simulation
    /// through the same path the runner uses, every entry passes the simulation's checks, and no
    /// skill, modifier or enemy asset exists outside the list. A bad asset fails here, before
    /// anyone meets it in a fight.
    /// </summary>
    public class ContentValidationTest
    {
        private static T[] All<T>() where T : UnityEngine.Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}")
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();

        private static GameContentAsset Content()
        {
            var all = All<GameContentAsset>();
            Assert.That(all.Length, Is.EqualTo(1), "exactly one GameContent asset");
            return all[0];
        }

        private static SimulationWorld WorldFromContent(GameContentAsset content)
        {
            var config = new SimulationConfig();
            content.ApplyTo(config);
            return new SimulationWorld(config);
        }

        /// <summary>Ticket 152: every item has a picture, and every placeholder picture is labelled AI (to be replaced).</summary>
        [Test]
        public void EveryItemHasAnIconAndEveryPlaceholderIsLabelled()
        {
            var content = Content();
            var items = content.Gear.Cast<IItemIcon>().Concat(content.Materials).Concat(content.Scrolls).Concat(content.Foods)
                .Concat(content.MealRecipes).Concat(content.Potions).Concat(content.CampingGear).Where(i => i != null).ToList();
            Assert.That(items.Count, Is.GreaterThan(100));
            var missing = items.Where(i => i.Icon == null).Select(i => i.Id).ToList();
            Assert.That(missing, Is.Empty, "items with no icon (run Refresh Content): " + string.Join(", ", missing));
            foreach (var icon in items.Select(i => i.Icon).Where(t => t != null).Distinct())
            {
                var path = AssetDatabase.GetAssetPath(icon);
                if (path.EndsWith("_AI.png")) Assert.That(AssetDatabase.GetLabels(icon), Does.Contain("AI"), path + " is a placeholder: labelled AI");
            }
        }

        [Test]
        public void ContentHasNoEmptyEntriesAndOneOfEachSettingsAsset()
        {
            var content = Content();

            Assert.That(All<ProgressionAsset>(), Is.EqualTo(new[] { content.Progression }), "one progression asset, the listed one");
            Assert.That(All<PlayerTuningAsset>(), Is.EqualTo(new[] { content.PlayerTuning }), "one tuning asset, the listed one");
            Assert.That(content.Skills, Is.Not.Empty.And.All.Not.Null);
            Assert.That(content.Modifiers, Is.All.Not.Null);
            Assert.That(content.Enemies, Is.Not.Empty.And.All.Not.Null);
        }

        [Test]
        public void EveryAssetIsInTheContentListSoNothingIsDefinedTwiceOrForgotten()
        {
            var content = Content();

            Assert.That(All<ClassDefinitionAsset>(), Is.SubsetOf(content.Classes));
            Assert.That(All<ShopAsset>(), Is.SubsetOf(content.Shops));
            Assert.That(All<SkillDefinitionAsset>(), Is.SubsetOf(content.Skills));
            Assert.That(All<ModifierDefinitionAsset>(), Is.SubsetOf(content.Modifiers));
            Assert.That(All<GearDefinitionAsset>(), Is.SubsetOf(content.Gear));
            Assert.That(content.Gear, Is.Unique.And.All.Not.Null);
            Assert.That(All<EnemyDefinitionAsset>(), Is.SubsetOf(content.Enemies));
            Assert.That(All<GateDefinitionAsset>(), Is.SubsetOf(content.Gates));
            Assert.That(All<BossDefinitionAsset>(), Is.SubsetOf(content.Bosses));
            Assert.That(content.Bosses, Is.Unique);
            Assert.That(content.Gates, Is.Unique);
            Assert.That(content.Skills, Is.Unique);
            Assert.That(content.Modifiers, Is.Unique);
            Assert.That(content.Enemies, Is.Unique);
            Assert.That(All<RaceAsset>(), Is.SubsetOf(content.Races));
            Assert.That(content.Races, Is.Unique.And.All.Not.Null);
        }

        /// <summary>
        /// Ticket 171: every wild animal is listed once, lives on known land, has some health, drops only listed ingredients (each with its
        /// icon), and is labelled AI; the townsfolk have species and a line for every role they speak in.
        /// </summary>
        [Test]
        public void EveryAnimalLivesSomewhereAndDropsListedIngredients()
        {
            var content = Content();
            Assert.That(All<AnimalDefinitionAsset>(), Is.SubsetOf(content.Animals), "every animal asset is in the list");
            Assert.That(content.Animals, Is.Unique.And.All.Not.Null);
            Assert.That(content.Animals.Select(a => a.Id), Is.Unique.And.All.Not.Empty);
            Assert.That(content.Animals.Select(a => a.Id), Is.SupersetOf(new[] { "sheep", "goat", "boar", "deer", "hare", "gull", "hawk" }), "Sicily's own");
            foreach (var animal in content.Animals)
            {
                Assert.That(animal.Habitats, Is.Not.Empty, animal.Id);
                Assert.That(animal.Habitats, Is.SubsetOf(Habitats.All), animal.Id);
                Assert.That(AssetDatabase.GetLabels(animal), Does.Contain("AI"), animal.Id + " is a placeholder");
                foreach (var drop in animal.Drops)
                {
                    Assert.That(drop.material, Is.Not.Null, $"{animal.Id}: a drop with no material");
                    Assert.That(content.Materials, Has.Member(drop.material), $"{animal.Id} drops {drop.material.Id}, which is not listed");
                    Assert.That(drop.material.IsIngredient, Is.True, $"{animal.Id} drops {drop.material.Id}: a cooking ingredient");
                    Assert.That(drop.material.Icon, Is.Not.Null, drop.material.Id + " has its icon");
                }
            }
            Assert.That(content.Animals.Count(a => a.Drops.Count > 0), Is.GreaterThan(content.Animals.Count / 2), "most drop something");
            var townsfolk = content.Townsfolk;
            Assert.That(townsfolk, Is.Not.Null, "the townsfolk asset is in the content");
            Assert.That(townsfolk.Species, Is.Not.Empty);
            foreach (var role in TownsfolkRoles.Spoken)
                Assert.That(townsfolk.Lines.Any(l => l.role == role && l.lines.Length > 0), Is.True, $"a line for a {role}");
            var world = WorldFromContent(content);
            Assert.That(world.Animals.Select(a => a.Id), Is.EquivalentTo(content.Animals.Select(a => a.Id)), "they load into the simulation");
        }

        /// <summary>
        /// Ticket 172: every business in each baked overworld (a shop, smithy, inn, chapel, market, stall, trade building) has its own stock list,
        /// every item on it is in the game, and its prices are set.
        /// </summary>
        [Test]
        public void EveryBusinessHasAStockListOfKnownItems()
        {
            var content = Content();
            var world = WorldFromContent(content); // the simulation refuses a business selling an unknown item
            var shops = content.Shops.Where(s => s != null && s.Business).ToDictionary(s => s.Id);
            var businesses = 0;
            foreach (var overworld in All<OverworldAsset>())
                foreach (var b in overworld.Buildings)
                {
                    if (b == null || !Interiors.IsBusiness(b.role) || b.ShopId == null) continue;
                    businesses++;
                    Assert.That(shops.TryGetValue(b.ShopId, out var shop), Is.True, $"{overworld.name}: the business {b.ShopId} has no stock list (Assets/Editor/GreyboxSceneBuilder.Shops.cs, then Refresh Content)");
                    Assert.That(shop.Wares, Is.Not.Empty, $"{b.ShopId} sells nothing");
                    Assert.That(shop.BuyPercent, Is.GreaterThanOrEqualTo(1));
                    foreach (var id in shop.Wares) Assert.That(world.WarePrice(world.Shops.First(s => s.Id == shop.Id), id), Is.GreaterThan(0), $"{b.ShopId} sells '{id}', which is no item");
                }
            Assert.That(businesses, Is.GreaterThan(50), "the towns have their businesses");
        }

        [Test]
        public void EveryEnemyAndBossHasARaceExceptARaidsCrystals()
        {
            var content = Content();
            var crystals = content.Gates.Where(g => g.IsRaid).Select(g => g.Raid.crystal).ToList();

            foreach (var enemy in content.Enemies)
            {
                if (crystals.Contains(enemy)) Assert.That(enemy.Race, Is.Null, $"{enemy.name}: a crystal is no race");
                else Assert.That(content.Races, Has.Member(enemy.Race), $"{enemy.name}: needs a race from the content list (ticket 63)");
            }
            foreach (var boss in content.Bosses)
                Assert.That(content.Races, Has.Member(boss.Race), $"{boss.name}: needs a race from the content list (ticket 63)");
        }

        [Test]
        public void EveryRaceHasAUniqueIdAndAPlaceholderLookLabelledAI()
        {
            var content = Content();

            Assert.That(content.Races.Select(r => r.Id), Is.Unique.And.All.Not.Empty);
            Assert.That(content.Races.Select(r => r.Id), Is.SupersetOf(new[] { "goblins", "beasts" }));
            foreach (var race in content.Races)
                Assert.That(AssetDatabase.GetLabels(race), Has.Member("AI"), $"{race.name}: its look is a placeholder (label it AI)");
        }

        [Test]
        public void EveryEliteIsListedBasedOnAListedEnemyAndLabelledAI()
        {
            var content = Content();

            Assert.That(All<EliteDefinitionAsset>(), Is.SubsetOf(content.Elites), "ticket 68: every elite is in the content list");
            Assert.That(content.Elites, Is.Unique.And.All.Not.Null);
            Assert.That(content.Elites.Select(e => e.Id), Is.Unique.And.All.Not.Empty);
            Assert.That(content.Elites.Select(e => e.Id), Is.SupersetOf(new[] { "grimfang", "bonecruncher", "snagtooth" }));
            foreach (var elite in content.Elites)
            {
                Assert.That(content.Enemies, Has.Member(elite.BasedOn), $"{elite.name}: based on an enemy in the content list");
                Assert.That(elite.DisplayName, Is.Not.Empty, elite.name);
                Assert.That(AssetDatabase.GetLabels(elite), Has.Member("AI"), $"{elite.name}: its look is a placeholder (label it AI)");
            }
            foreach (var gate in content.Gates)
            foreach (var elite in gate.Elites)
                Assert.That(content.Elites, Has.Member(elite), $"{gate.name} names an elite missing from the content list");

            var world = WorldFromContent(content);
            foreach (var elite in content.Elites)
            {
                var definition = world.EliteById(elite.Id);
                Assert.That(definition, Is.Not.Null, elite.name);
                Assert.DoesNotThrow(() => world.SpawnEnemy(definition.Enemy, Vec3.Zero), elite.name);
                foreach (var item in definition.Loot)
                    Assert.That(world.LootById(item.Id), Is.Not.Null, $"{elite.name}: {item.Id} sells like any drop");
            }
        }

        [Test]
        public void ThornwoodHollowHasGoblinElitesNowAndThen()
        {
            var thornwood = Content().Gates.Single(g => g.Id == "thornwood-hollow");

            Assert.That(thornwood.Elites.Select(e => e.Id), Is.EquivalentTo(new[] { "bonecruncher", "snagtooth" }));
            Assert.That(thornwood.EliteChancePercent, Is.InRange(1, 50));
            Assert.That(thornwood.MaxElites, Is.EqualTo(1));
        }

        [Test]
        public void GoblinsTakeExtraHolyAndBeastsExtraFire()
        {
            var races = Content().Races.ToDictionary(r => r.Id, r => r.ToDefinition());

            Assert.That(races["goblins"].DamagePercentFor(new[] { SkillTags.Holy }), Is.GreaterThan(100));
            Assert.That(races["beasts"].DamagePercentFor(new[] { SkillTags.Fire }), Is.GreaterThan(100));
        }

        [Test]
        public void EveryClericSkillIsHoly()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);

            var cleric = config.Skills.Where(s => s.ClassId == "cleric").ToList();
            Assert.That(cleric, Is.Not.Empty);
            foreach (var skill in cleric) Assert.That(skill.Tags, Has.Member(SkillTags.Holy), skill.Id);
        }

        private static IEnumerable<EncounterAsset> Encounters(GateDefinitionAsset gate) => gate.Rooms.Select(r => r.encounter).Where(e => e != null);

        [Test]
        public void NoRoomPieceStillHoldsItsOwnEnemies()
        {
            // Ticket 72: enemies live in encounters now; a piece still holding some was missed by the split.
            foreach (var room in All<RoomPieceAsset>())
                Assert.That(room.HasLegacyEnemies, Is.False, $"{room.name}: run Hunter System > Split Rooms Into Encounters");
        }

        [Test]
        public void EveryGateIsACompleteChainOfRoomPieces()
        {
            var content = Content();
            Assert.That(content.Gates, Is.Not.Empty.And.All.Not.Null);
            Assert.That(content.Gates.Select(g => g.Id), Is.Unique, "gate ids name gates in saves and over the network");
            var config = new SimulationConfig();
            content.ApplyTo(config);

            foreach (var asset in content.Gates)
            {
                Assert.That(asset.Id, Is.Not.Empty, asset.name);
                Assert.That(asset.Rooms, Is.Not.Empty, $"{asset.name}: rooms");
                Assert.That(asset.Rooms.Select(r => r.room), Has.All.Not.Null, $"{asset.name}: a room entry with no room piece");
                Assert.That(asset.LegacyRooms, Is.Empty, $"{asset.name}: rooms listed the pre-ticket-72 way (run Hunter System > Split Rooms Into Encounters)");
                Assert.That(asset.Rooms[0].encounter, Is.Null, $"{asset.name}: the entrance room is safe to arrive in");
                // Ticket 73: labels, encounters that fit their rooms, and the gate's shape (overlaps, doorways, reach, checkpoints, the boss at an end).
                Assert.That(asset.RoomProblems(), Is.Empty, $"{asset.name}: a broken gate");
                foreach (var encounter in asset.Rooms.Select(r => r.encounter).Where(e => e != null))
                {
                    foreach (var spawn in encounter.Spawns)
                    {
                        Assert.That(spawn.enemy, Is.Not.Null, $"{encounter.name}: a spawn with no enemy");
                        Assert.That(content.Enemies, Has.Member(spawn.enemy), $"{encounter.name}: an enemy that is not in the content list");
                    }
                }

                foreach (var modifier in asset.RewardPool)
                    Assert.That(content.Modifiers, Has.Member(modifier), $"{asset.name}: a reward that is not in the content list");
                foreach (var gear in asset.GearPool)
                    Assert.That(content.Gear, Has.Member(gear), $"{asset.name}: gear that is not in the content list");
                foreach (var encounter in asset.Rooms.Select(r => r.encounter).Where(e => e != null && e.Boss != null))
                    Assert.That(content.Bosses, Has.Member(encounter.Boss), $"{encounter.name}: a boss that is not in the content list");

                var gate = config.Gates.Single(g => g.Id == asset.Id);
                Assert.DoesNotThrow(() => new GateLayout(gate), $"{asset.name}: it lays out");
                Assert.That(gate.SoloRevives, Is.EqualTo(3), $"{asset.name}: the spec's three solo revives");
                Assert.That(gate.Rooms.SelectMany(r => r.Spawns).Select(sp => sp.Enemy).Distinct().Count(),
                    Is.EqualTo(Encounters(asset).SelectMany(e => e.Spawns).Select(sp => sp.enemy).Distinct().Count() +
                               Encounters(asset).Where(e => e.Boss != null).Select(e => e.Boss).Distinct().Count()),
                    $"{asset.name}: each enemy type is one shared definition, so snapshots stay small");
            }
        }

        [Test]
        public void EveryBossHasReadableAttacksAndUsableAdds()
        {
            var content = Content();
            Assert.That(content.Bosses, Is.Not.Empty.And.All.Not.Null);
            foreach (var boss in content.Bosses)
            {
                Assert.That(boss.Attacks, Is.Not.Empty, $"{boss.name}: attacks");
                Assert.That(boss.Attacks.Select(a => a.kind), Is.Unique, $"{boss.name}: at most one attack of each kind");
                Assert.That(boss.Attacks.Select(a => a.windupSeconds), Has.All.GreaterThanOrEqualTo(0.5f),
                    $"{boss.name}: every telegraph long enough to read (half a second)");
                Assert.That(boss.Attacks.Where(a => a.kind == BossAttackKind.Charge).Select(a => a.speed), Has.All.GreaterThan(0f),
                    $"{boss.name}: a charge needs speed");
                foreach (var add in boss.EnrageAdds)
                    Assert.That(content.Enemies, Has.Member(add.enemy), $"{boss.name}: an add that is not in the content list");
            }
        }

        [Test]
        public void TheHubSitsClearOfEveryGate()
        {
            var content = Content();
            Assert.That(content.Hub, Is.Not.Null, "the content has a hub");
            Assert.That(All<HubAsset>().Length, Is.EqualTo(1), "one hub");
            var config = new SimulationConfig();
            content.ApplyTo(config);
            var hub = config.Hub.Floor;
            foreach (var gate in config.Gates)
            foreach (var room in new GateLayout(gate).Rooms)
            {
                var overlaps = room.MinX < hub.MaxX && room.MaxX > hub.MinX && room.MinZ < hub.MaxZ && room.MaxZ > hub.MinZ;
                Assert.That(overlaps, Is.False, $"{gate.Id}: a room overlaps the hub");
            }
        }

        [Test]
        public void EveryStorySceneHasLinesAndAValidTrigger()
        {
            var content = Content();
            Assert.That(content.Scenes, Is.Not.Empty.And.All.Not.Null, "the content has a story scene");
            Assert.That(All<TextSceneAsset>(), Is.SubsetOf(content.Scenes));
            Assert.That(content.Scenes.Select(s => s.Id), Is.Unique, "scene ids name scenes in saves");
            foreach (var scene in content.Scenes)
            {
                Assert.That(scene.Id, Is.Not.Empty, scene.name);
                Assert.That(scene.Lines, Is.Not.Empty, $"{scene.name}: lines");
                Assert.That(scene.Lines.Select(l => l.text), Has.All.Not.Empty, $"{scene.name}: an empty line");
                if (scene.Trigger == StoryTrigger.GateCleared || scene.Trigger == StoryTrigger.RankUpQuestTaken)
                    Assert.That(content.Gates, Has.Member(scene.Gate), $"{scene.name}: plays after a gate that is not in the content");
                if (scene.Trigger == StoryTrigger.RankPromotion)
                    Assert.That(RankIds(content), Has.Member(scene.Rank).And.Not.EqualTo(RankIds(content).FirstOrDefault()),
                        $"{scene.name}: plays on a promotion to a rank the progression does not have");
            }
        }

        [Test]
        public void EveryFriendSeatNamesARealClassAndEveryClassHasItsRunLines()
        {
            // Ticket 52: scene lines name a friend by class; a typo would silence that friend for good.
            var content = Content();
            var classes = content.Classes.Select(c => c.Id).ToList();
            foreach (var scene in content.Scenes)
                foreach (var line in scene.Lines.Where(l => FriendCast.IsSeat(l.speaker, out _)))
                {
                    FriendCast.IsSeat(line.speaker, out var classId);
                    Assert.That(classes, Has.Member(classId), $"{scene.name}: a friend seat for a class the game does not have");
                }
            Assert.That(content.Scenes.Select(s => s.Id), Has.Member("friends-set-out"), "the friends set out with the hunter");
            Assert.That(content.FriendLines, Is.Not.Null, "the friends' lines in runs");
            foreach (var classId in classes)
                foreach (var moment in new[] { FriendMoment.EnteringGate, FriendMoment.ClearingGate })
                    Assert.That(content.FriendLines.LineFor(classId, moment, 0), Is.Not.Null.And.Not.Empty, $"{classId} has a line for {moment}");
        }

        [Test]
        public void EveryPetCanBeGotAndAsksForRealFood()
        {
            var content = Content();
            var pets = content.PetList;
            Assert.That(pets.Count, Is.GreaterThan(0));
            var rewards = content.Gates.Select(g => g.RewardPetId).Where(id => !string.IsNullOrEmpty(id)).ToList();
            foreach (var pet in pets)
            {
                Assert.That(!string.IsNullOrEmpty(pet.tameIngredient) || rewards.Contains(pet.id), $"{pet.id} can be tamed or is a gate reward");
                if (!string.IsNullOrEmpty(pet.tameIngredient))
                    Assert.That(content.Materials.Any(m => m.Id == pet.tameIngredient && m.IsIngredient), $"{pet.id}'s food '{pet.tameIngredient}' is an ingredient in the game");
            }
            foreach (var id in rewards) Assert.That(pets.Any(p => p.id == id), $"a gate rewards the pet '{id}'");
        }

        [Test]
        public void EveryFerryHasTwoDocksApart()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            Assert.That(config.Ferries.Count, Is.GreaterThanOrEqualTo(2), "an Egadi and an Aeolian ferry");
            foreach (var ferry in config.Ferries)
            {
                Assert.That((ferry.Port - ferry.Harbour).Length, Is.GreaterThan(ferry.Radius * 4f), $"{ferry.Id}: the docks are apart");
                Assert.That(string.IsNullOrEmpty(ferry.OpenRegionId) || ferry.OpenRegionId == "riftlands", $"{ferry.Id}: a region the story opens");
            }
        }

        [Test]
        public void TheFirstSideQuestIsAnEClassLeakOfferedAfterTheWarren()
        {
            var content = Content();
            var config = new SimulationConfig();
            content.ApplyTo(config);
            var quest = config.SideQuests.Single(q => q.Id == "leak-at-the-village");
            Assert.That(quest.Rank, Is.EqualTo("E"));
            Assert.That(quest.AfterGateId, Is.EqualTo("goblin-warren"), "offered once the training mission is cleared");
            Assert.That(config.Gates.Single(g => g.Id == quest.GateId).Rank, Is.EqualTo("E"), "an E-rank gate");
            Assert.That(quest.GiverNearGateId, Is.EqualTo(quest.GateId), "a village near the leak asks");
            Assert.That(quest.RewardGold, Is.GreaterThan(0), "it pays");
            Assert.That(content.SideQuests.Single(q => q.Id == quest.Id).OfferText, Does.Contain(TextSceneAsset.Unwritten), "its words are blank markers (ADR 0009)");
            Assert.That(config.SideQuests.Select(q => q.Id).Distinct().Count(), Is.EqualTo(config.SideQuests.Count));
            Assert.That(quest.RewardTownPoints, Is.GreaterThan(0), "its village grows when it is helped (ticket 162)");
            Assert.That(content.Scenes.SelectMany(sc => sc.Lines).Any(l => l.ifQuestDone == quest.Id), "a later scene has a line only a helped world hears (ticket 162)");
            foreach (var line in content.Scenes.SelectMany(sc => sc.Lines))
                foreach (var named in new[] { line.ifQuestDone, line.ifQuestNotDone }.Where(n => !string.IsNullOrEmpty(n)))
                    Assert.That(config.SideQuests.Any(q => q.Id == named), $"a scene line names the side quest '{named}', which the game has");
        }

        [Test]
        public void TheFirstCraftingMaterialsExistAtRealTiers()
        {
            // Ticket 127: 10 overworld materials (5 kinds, 2 tiers), 3 ores and 8 special materials.
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            Assert.That(config.Materials.Count(m => !m.IsIngredient), Is.EqualTo(21), "crafting materials; ingredients are counted apart (ticket 133)");
            Assert.That(config.Materials.Select(m => m.Id), Is.Unique);
            var ranks = config.Progression.Ranks.Select(r => r.Id).ToArray();
            foreach (var m in config.Materials)
            {
                Assert.That(ranks, Has.Member(m.Tier), $"{m.Name}: its tier is a real rank");
                Assert.That(m.SellValue, Is.GreaterThanOrEqualTo(1), m.Name);
            }
        }

        [Test]
        public void EveryGateHasOreVeinsAndEveryRaceNamesARealMaterial()
        {
            // Ticket 129: two or three veins in each gate, and a race's special material is one of the game's.
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            foreach (var gate in config.Gates.Where(g => g.Rooms.Count > 0))
                Assert.That(gate.Rooms.Sum(r => r.Veins.Count), Is.InRange(2, 3), $"{gate.Name}: ore veins");
            var materials = config.Materials.Select(m => m.Id).ToArray();
            var races = config.Gates.SelectMany(g => g.Rooms).SelectMany(r => r.Spawns).Select(s => s.Enemy.Race).Where(r => r != null).Distinct();
            foreach (var race in races) Assert.That(materials, Has.Member(race.SpecialMaterialId), $"{race.Name}'s special material");
        }

        [Test]
        public void TheFirstFoodsAndCampingKitsAreSoldAndBetterKitsWearSlower()
        {
            // Ticket 119: three foods and three kits; the exchange sells and repairs them.
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            Assert.That(config.Foods.Select(f => f.Id), Is.EquivalentTo(new[] { "plain-rations", "hearty-meal", "travel-rations" }));
            var kits = config.CampingGear.OrderByDescending(k => k.Price).ToList();
            Assert.That(kits.Count, Is.EqualTo(3));
            Assert.That(kits.Select(k => k.WearPerCamp), Is.Ordered.Ascending.And.Unique.Or.Ordered.Ascending, "dearer kits wear no faster");
            var exchange = config.Shops.Single(s => s.Id == "guild-exchange");
            Assert.That(exchange.Repairs, Is.True);
            Assert.That(exchange.Stock, Is.SupersetOf(config.Foods.Select(f => f.Id).Concat(config.CampingGear.Select(k => k.Id))));
        }

        [Test]
        public void TheCellarWarrenIsATwoFloorGateWithItsBossOnTheLast()
        {
            // Ticket 117: the test gate. Each floor's layout is valid, and stairs lie inside their rooms.
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var gate = config.Gates.Single(g => g.Id == "cellar-warren");
            Assert.That(gate.FloorCount, Is.EqualTo(2));
            for (var f = 0; f < gate.FloorCount; f++)
            {
                var floor = gate.FloorAt(f);
                Assert.That(GateLayout.Sketch(floor).Problems, Is.Empty, $"floor {f + 1}'s layout");
            }
            Assert.That(gate.FloorAt(0).HasBoss, Is.False);
            Assert.That(gate.FloorAt(1).HasBoss, Is.True, "the boss is on the last floor");
            var layout = new GateLayout(gate.FloorAt(0));
            var stairs = layout.InRoom(gate.StairsRoom < 0 ? gate.Rooms.Count - 1 : gate.StairsRoom, gate.StairsOffset);
            Assert.That(layout.Rooms.Any(r => r.Contains(stairs)), Is.True, "the first floor's stairs are on its floor");
        }

        [Test]
        public void TheFishCreaturesTakeLightningAndFourSpellsCarryIt()
        {
            // Ticket 97: lightning is a standard tag; two Wizard spells and two Warlock skills carry it; the race takes 150 % from it.
            Assert.That(SkillTags.Standard, Has.Member(SkillTags.Lightning));
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var lightning = config.Skills.Where(s => s.Tags.Contains("lightning")).ToList();
            Assert.That(lightning.Count(s => s.ClassId == "wizard"), Is.GreaterThanOrEqualTo(2));
            Assert.That(lightning.Count(s => s.ClassId == "warlock"), Is.GreaterThanOrEqualTo(2));
            var effects = lightning.Select(s => s.Effect).ToList();
            Assert.That(effects.Contains(SkillEffectKind.Projectile) && effects.Contains(SkillEffectKind.Area), Is.True, "a bolt and an area spell");
            var lunger = Content().Enemies.Single(e => e != null && e.name == "FishLunger").ToDefinition();
            var spitter = Content().Enemies.Single(e => e != null && e.name == "FishSpitter").ToDefinition();
            Assert.That(lunger.Race.DamagePercentFor(new[] { "lightning" }), Is.EqualTo(150));
            Assert.That(lunger.Skirmisher, Is.Not.Null);
            Assert.That(spitter.Ranged, Is.Not.Null);
            Assert.That(spitter.Race.Id, Is.EqualTo("fish-creatures"));
        }

        [Test]
        public void TheMermaidsHaveASingerASpearThrowerAndASiren()
        {
            // Ticket 98: lightning 150 %; support, ranged and siren behaviours.
            var content = Content();
            EnemyDefinition Enemy(string name) => content.Enemies.Single(e => e != null && e.name == name).ToDefinition();
            var singer = Enemy("MermaidSinger");
            var thrower = Enemy("MermaidSpearThrower");
            var siren = Enemy("MermaidSiren");
            Assert.That(new[] { singer, thrower, siren }.Select(e => e.Race.Id).Distinct(), Is.EqualTo(new[] { "mermaids" }));
            Assert.That(siren.Race.DamagePercentFor(new[] { "lightning" }), Is.EqualTo(150));
            Assert.That(singer.Support, Is.Not.Null);
            Assert.That(thrower.Ranged, Is.Not.Null);
            Assert.That(siren.Siren, Is.Not.Null);
            Assert.That(siren.AttackWindupSeconds, Is.GreaterThan(0.5f), "the song is telegraphed");
        }

        [Test]
        public void EveryGatesLevelIsInsideItsRanksBandAndTheTablesStartAtOneHundred()
        {
            // Ticket 116.
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var p = config.Progression;
            Assert.That(p.EnemyHealthPercentByLevel.Length, Is.EqualTo(p.LevelCap));
            Assert.That(p.EnemyDamagePercentByLevel.Length, Is.EqualTo(p.LevelCap));
            Assert.That(p.EnemyHealthPercentByLevel[0], Is.EqualTo(100), "level 1 plays as it always did");
            Assert.That(p.EnemyDamagePercentByLevel[0], Is.EqualTo(100));
            Assert.That(p.EnemyHealthPercentByLevel, Is.Ordered.Ascending, "higher levels are tougher");
            foreach (var gate in config.Gates.Where(g => g.Rank != null))
            {
                Assert.That(gate.Level == 0 || (gate.Level >= p.FirstLevelOf(gate.Rank) && gate.Level <= p.LastLevelOf(gate.Rank)), Is.True, $"{gate.Name}: level {gate.Level} is inside rank {gate.Rank}'s band");
            }
        }

        [Test]
        public void TheDragonKinHaveAWardenAWyvernAndADrake()
        {
            // Ticket 99: fire 25 %, projectile 150 %; a guarded fire-breather, a diving skirmisher, a strengthening caster that does not heal.
            var content = Content();
            EnemyDefinition Enemy(string name) => content.Enemies.Single(e => e != null && e.name == name).ToDefinition();
            var warden = Enemy("DragonWarden");
            var wyvern = Enemy("Wyvern");
            var drake = Enemy("Drake");
            Assert.That(new[] { warden, wyvern, drake }.Select(e => e.Race.Id).Distinct(), Is.EqualTo(new[] { "dragon-kin" }));
            Assert.That(warden.Race.DamagePercentFor(new[] { "fire" }), Is.EqualTo(25));
            Assert.That(warden.Race.DamagePercentFor(new[] { "projectile" }), Is.EqualTo(150));
            Assert.That(warden.Guard, Is.Not.Null);
            Assert.That(warden.Breath, Is.Not.Null);
            Assert.That(warden.Breath.Range, Is.GreaterThan(warden.AttackRange));
            Assert.That(wyvern.Skirmisher, Is.Not.Null);
            Assert.That(wyvern.Skirmisher.DiveHeight, Is.GreaterThan(0f));
            Assert.That(drake.Support, Is.Not.Null);
            Assert.That(drake.Support.HealPercent, Is.Zero, "it strengthens but does not heal");
        }

        [Test]
        public void TheZombiesHaveAShamblerABloaterAndASpitter()
        {
            // Ticket 96: fire 150 %; the bloater bursts into a telegraphed cloud; the spitter's shot leaves a puddle.
            var content = Content();
            EnemyDefinition Enemy(string name) => content.Enemies.Single(e => e != null && e.name == name).ToDefinition();
            var shambler = Enemy("Shambler");
            var bloater = Enemy("Bloater");
            var spitter = Enemy("ZombieSpitter");
            Assert.That(new[] { shambler, bloater, spitter }.Select(e => e.Race.Id).Distinct(), Is.EqualTo(new[] { "zombies" }));
            Assert.That(shambler.Race.DamagePercentFor(new[] { "fire" }), Is.EqualTo(150));
            Assert.That(shambler.MaxHealth, Is.LessThan(bloater.MaxHealth), "cheap and weak");
            Assert.That(shambler.MoveSpeed, Is.LessThan(2f), "slow");
            Assert.That(bloater.Burst, Is.Not.Null);
            Assert.That(bloater.Burst.WarnSeconds, Is.GreaterThan(0f), "the cloud is telegraphed");
            Assert.That(spitter.Ranged, Is.Not.Null);
            Assert.That(spitter.Ranged.PuddleSeconds, Is.GreaterThan(0f));
        }

        [Test]
        public void TheSkeletonsAreARaceWithAnArcherAndASwordsman()
        {
            // Ticket 95: holy takes 150 %, projectiles 75 %; an archer and a skirmisher built on the existing behaviours.
            var content = Content();
            var archer = content.Enemies.Single(e => e != null && e.name == "SkeletonArcher").ToDefinition();
            var sword = content.Enemies.Single(e => e != null && e.name == "SkeletonSwordsman").ToDefinition();
            Assert.That(archer.Race.Id, Is.EqualTo(sword.Race.Id));
            Assert.That(archer.Race.Id, Is.EqualTo("skeletons"));
            Assert.That(archer.Race.DamagePercentFor(new[] { "holy" }), Is.EqualTo(150));
            Assert.That(archer.Race.DamagePercentFor(new[] { "projectile" }), Is.EqualTo(75));
            Assert.That(archer.Race.DamagePercentFor(new[] { "fire" }), Is.EqualTo(100));
            Assert.That(archer.Ranged, Is.Not.Null, "it shoots");
            Assert.That(sword.Skirmisher, Is.Not.Null, "it darts in and out");
            Assert.That(content.Races.Single(r => r.Id == "skeletons").SpecialMaterialId, Is.EqualTo("bone-dust"));
        }

        [Test]
        public void EverySkillCostsMana()
        {
            // Ticket 118: skills spend mana on top of their cooldown; only weapon attacks are free.
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            foreach (var skill in config.Skills) Assert.That(skill.ManaCost, Is.GreaterThan(0), $"{skill.Name}: a skill has a mana cost");
            Assert.That(config.PlayerMaxMana, Is.GreaterThan(0));
        }

        [Test]
        public void TheGameLevelCapIs20WithItsCurveAndBands()
        {
            // Ticket 112.
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var p = config.Progression;
            Assert.That(p.LevelCap, Is.EqualTo(20));
            Assert.That(p.XpToNextLevel.Length, Is.EqualTo(19));
            Assert.That(p.FreePointsPerLevel, Is.EqualTo(15));
            Assert.That(p.Ranks.Select(r => r.FirstLevel), Is.EqualTo(new[] { 1, 5, 9, 13, 17, 20 }));
            Assert.That(config.Classes, Has.All.Matches<ClassDefinition>(c => c.StatsPerLevel.Max() == 5), "class bonuses are 5 a level");
        }

        [Test]
        public void ARankUpQuestGateHasARankBelowTheLastAndABoss()
        {
            // Ticket 109: a quest promotes from its gate's rank to the next, and makes the boss harder, so it needs both.
            var content = Content();
            var config = new SimulationConfig();
            content.ApplyTo(config);
            var ranks = RankIds(content);
            foreach (var gate in config.Gates.Where(g => g.RankUpQuest != null))
            {
                Assert.That(ranks, Has.Member(gate.Rank), $"{gate.Name}: a rank-up quest needs the gate's rank");
                Assert.That(System.Array.IndexOf(ranks, gate.Rank), Is.LessThan(ranks.Length - 1), $"{gate.Name}: there is no rank above to promote to");
                Assert.That(gate.HasBoss, Is.True, $"{gate.Name}: the quest makes the boss harder");
                Assert.That(gate.RankUpQuest.BossHealthPercent, Is.GreaterThanOrEqualTo(100));
                Assert.That(gate.RankUpQuest.BossDamagePercent, Is.GreaterThanOrEqualTo(100));
            }
        }

        private static string[] RankIds(GameContentAsset content)
        {
            var config = new SimulationConfig();
            content.ApplyTo(config);
            return config.Progression.Ranks.Select(r => r.Id).ToArray();
        }

        [Test]
        public void TheRanksRiseEToSAndOpenNewRegions()
        {
            // Ticket 25: each rank's band and the regions it opens are configuration.
            var content = Content();
            var config = new SimulationConfig();
            content.ApplyTo(config);
            var ranks = config.Progression.Ranks;
            Assert.That(ranks.Select(r => r.Id), Is.EqualTo(new[] { "E", "D", "C", "B", "A", "S" }), "the spec's ranks, lowest first");
            Assert.That(ranks[0].FirstLevel, Is.EqualTo(1), "every new hunter is E-rank");
            Assert.That(ranks.Select(r => r.FirstLevel), Is.Ordered.Ascending.And.Unique, "each band starts above the last");
            Assert.That(ranks.Single(r => r.Id == "A").FirstLevel, Is.LessThanOrEqualTo(config.Progression.LevelCap), "A-rank is reachable in the main game");
            Assert.That(ranks.Count(r => r.GrantsMount), Is.EqualTo(1), "one rank brings the first mount");

            var continent = AssetDatabase.LoadAssetAtPath<OverworldAsset>("Assets/Data/Overworld/Continent.asset");
            Assert.That(continent, Is.Not.Null, "the continent");
            var starting = continent.ToDefinition().StartingRegions;
            foreach (var rank in ranks)
            foreach (var region in rank.OpensRegions)
                Assert.That(!string.IsNullOrEmpty(region) && !starting.Contains(region), Is.True, $"{rank.Id}-rank opens '{region}', which is empty or open from the start");

            foreach (var gate in content.Gates)
                Assert.That(string.IsNullOrEmpty(gate.Rank) || ranks.Any(r => r.Id == gate.Rank), Is.True, $"{gate.name}: licensed at a rank the progression does not have");
        }

        [Test]
        public void EveryClassesSpecialtyTreeHasATrialPerTier()
        {
            // Ticket 26: a tree of two tiers, two at D and two at B under each D one, each tier unlocked by the class's
            // trial at that rank. A class whose tree is all stubs may have no trials yet; one with a built specialty must.
            var content = Content();
            var config = new SimulationConfig();
            content.ApplyTo(config);
            var world = new SimulationWorld(config); // also validates the trees, the trials and the specialty skills
            var progression = config.Progression;
            var continent = AssetDatabase.LoadAssetAtPath<OverworldAsset>("Assets/Data/Overworld/Continent.asset").ToDefinition();
            foreach (var c in config.Classes)
            {
                if (!c.Specialties.Any(world.IsSpecialtyBuilt)) continue;
                var d = c.Specialties.Where(s => s.Rank == "D").ToList();
                Assert.That(d.Count, Is.EqualTo(2), $"{c.Name}: two D-rank specialties");
                Assert.That(d.All(s => s.ParentId == null), Is.True, $"{c.Name}: the D tier is the root");
                foreach (var root in d)
                    Assert.That(c.Specialties.Count(s => s.Rank == "B" && s.ParentId == root.Id), Is.EqualTo(2), $"{c.Name}: two B-rank branches under {root.Name}");
                Assert.That(c.Specialties.All(s => s.Rank == "D" || s.Rank == "B"), Is.True, $"{c.Name}: the tiers are D and B");

                var trials = c.TrialGateIds.Select(id => config.Gates.Single(g => g.Id == id)).ToList();
                Assert.That(trials.Select(g => g.Rank), Is.EquivalentTo(new[] { "D", "B" }), $"{c.Name}: one trial per tier");
                foreach (var trial in trials)
                    Assert.That(continent.SiteOf(trial.Id), Is.Null, $"{c.Name}: the guild posts {trial.Name}; it has no site to find");
                foreach (var built in c.Specialties.Where(s => s.ParentId != null && world.IsSpecialtyBuilt(s)))
                    Assert.That(world.IsSpecialtyBuilt(c.Specialties.Single(s => s.Id == built.ParentId)), Is.True, $"{c.Name}: {built.Name} is built, so the way to it must be too");
            }
            foreach (var id in new[] { "warrior", "rogue", "archer", "wizard", "monk", "cleric", "warlock", "summoner" })
                Assert.That(config.Classes.Single(c => c.Id == id).Specialties.Where(world.IsSpecialtyBuilt).Count(), Is.EqualTo(6), $"{id}: ticket 54 fills the whole tree");
        }

        [Test]
        public void ListTheWritingStillToDo()
        {
            // Not a failure: a list for the developer of every text slot still holding its "write me" marker.
            var content = Content();
            var unwritten = content.Gates.Where(g => g.Intel == null || g.Intel.Contains(TextSceneAsset.Unwritten)).Select(g => $"gate intel: {g.DisplayName}")
                .Concat(content.Scenes.SelectMany(s => s.Lines.Select((l, i) => (s, l, i)))
                    .Where(x => (x.l.text ?? "").Contains(TextSceneAsset.Unwritten) || (x.l.speaker ?? "").StartsWith("["))
                    .Select(x => $"scene {x.s.Id}, line {x.i + 1}: {x.l.text}"))
                .Concat(content.SideQuests.Where(q => q.DisplayName.Contains(TextSceneAsset.Unwritten) || q.OfferText.Contains(TextSceneAsset.Unwritten) || q.ThanksText.Contains(TextSceneAsset.Unwritten)).Select(q => $"side quest {q.Id}: name, offer or thanks"))
                .Concat((content.FriendLines?.Entries ?? new FriendLinesAsset.Entry[0]).Where(e => (e.text ?? "").Contains(TextSceneAsset.Unwritten))
                    .Select(e => $"friend line, {e.classId}, {e.moment}: {e.text}"))
                .ToList();
            TestContext.WriteLine(unwritten.Count == 0 ? "All text is written." : $"{unwritten.Count} text slots to write:\n  " + string.Join("\n  ", unwritten));
            Assert.Pass($"{unwritten.Count} text slots to write");
        }

        [Test]
        public void PartyScalingMakesBiggerPartiesFaceMoreNeverLess()
        {
            var content = Content();
            Assert.That(content.PartyScaling, Is.Not.Null, "the content has party scaling");
            var config = new SimulationConfig();
            content.ApplyTo(config);
            var tiers = new[] { config.PartyScaling.Solo, config.PartyScaling.Small, config.PartyScaling.Large };
            Assert.That((tiers[0].HealthPercent, tiers[0].DamagePercent, tiers[0].SpawnPercent), Is.EqualTo((100, 100, 100)),
                "solo is the gate as authored, so every normal gate stays soloable");
            for (var i = 1; i < tiers.Length; i++)
            {
                Assert.That(tiers[i].HealthPercent, Is.GreaterThanOrEqualTo(tiers[i - 1].HealthPercent), "health never drops as the party grows");
                Assert.That(tiers[i].DamagePercent, Is.GreaterThanOrEqualTo(tiers[i - 1].DamagePercent), "damage never drops as the party grows");
                Assert.That(tiers[i].SpawnPercent, Is.GreaterThanOrEqualTo(tiers[i - 1].SpawnPercent), "numbers never drop as the party grows");
            }
        }

        [Test]
        public void ABaseJumpClearsNoEnemy()
        {
            // Jumping over an enemy is for classes that raise the jump (the developer's rule).
            var config = new SimulationConfig();
            var content = Content();
            content.ApplyTo(config);
            var heights = content.Enemies.Select(e => e.ToDefinition().Height)
                .Concat(config.Gates.SelectMany(g => g.Rooms).SelectMany(r => r.Spawns).Select(s => s.Enemy.Height));
            Assert.That(heights, Has.All.GreaterThan(config.JumpHeight));
        }

        [Test]
        public void EveryGateWithABossHasARewardPool()
        {
            foreach (var gate in Content().Gates.Where(g => Encounters(g).Any(e => e.Boss != null)))
                Assert.That(gate.RewardPool, Is.Not.Empty.And.All.Not.Null, $"{gate.name}: a boss gate gives a guaranteed reward");
        }

        [Test]
        public void EverySkillPassesValidation()
        {
            Assert.DoesNotThrow(() => WorldFromContent(Content()));
        }

        [Test]
        public void EveryModifierPassesValidation()
        {
            var content = Content();
            var world = WorldFromContent(content);
            var player = new PlayerId(1);
            world.AddPlayer(player, Vec3.Zero);

            foreach (var asset in content.Modifiers)
                Assert.DoesNotThrow(() => world.GrantModifier(player, asset.ToDefinition()), asset.name);
        }

        [Test]
        public void EveryEnemyLoads()
        {
            var content = Content();
            var world = WorldFromContent(content);

            foreach (var asset in content.Enemies)
                Assert.DoesNotThrow(() => world.SpawnEnemy(asset.ToDefinition(), Vec3.Zero), asset.name);
        }

        [Test]
        public void EverySkillHasOneScrollLockedToItsClassOrSpecialty()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            new SimulationWorld(config); // names a real skill, class and specialty, or the world refuses to start

            foreach (var skill in config.Skills)
            {
                var scrolls = config.Scrolls.Where(s => s.SkillId == skill.Id).ToArray();
                Assert.That(scrolls.Length, Is.EqualTo(1), $"{skill.Name}: one scroll teaches it");
                if (skill.SpecialtyId != null) Assert.That(scrolls[0].SpecialtyIds, Is.EqualTo(new[] { skill.SpecialtyId }), $"{skill.Name}: locked to its specialty");
                else if (skill.ClassId != null) Assert.That(scrolls[0].ClassIds, Does.Contain(skill.ClassId), $"{skill.Name}: locked to its class (a fusion may add another)");
            }
        }

        [Test]
        public void EveryGateDropsScrollsAndEveryScrollDropsSomewhere()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            new SimulationWorld(config);

            foreach (var gate in config.Gates)
                Assert.That(gate.RewardPool.OfType<ScrollDefinition>().Count(), Is.GreaterThanOrEqualTo(1), $"{gate.Name}: its drop list has a scroll");
            var dropped = config.Gates.SelectMany(g => g.RewardPool.OfType<ScrollDefinition>()).Select(s => s.Id).ToHashSet();
            var fused = config.Fusions.Select(f => f.ResultScrollId).ToHashSet();
            foreach (var scroll in config.Scrolls)
                Assert.That(dropped.Contains(scroll.Id) || fused.Contains(scroll.Id), Is.True, $"{scroll.Name}: some gate drops it, or a fusion makes it");
            Assert.That(config.ScrollChancePercent, Is.InRange(1, 100));
        }

        [Test]
        public void ListTheQuestScrollsStillToPick()
        {
            // Not a failure (ticket 115): a list for the developer of every quest and class still without its scroll.
            var content = Content();
            var tables = content.Gates.Where(g => g != null && g.ClassScrolls.Count > 0).ToList();
            var empty = tables.SelectMany(g => g.ClassScrolls.Where(e => e.scroll == null).Select(e => $"{g.DisplayName}: {(e.characterClass != null ? e.characterClass.DisplayName : "(no class)")}")).ToList();
            TestContext.WriteLine($"{empty.Count} quest scrolls still to pick, across {tables.Count} quests:\n" + string.Join("\n", empty));
            Assert.That(tables.Count, Is.GreaterThan(0), "the rank-up quests and trials have their tables");
            foreach (var g in tables)
                Assert.That(g.ClassScrolls.Select(e => e.characterClass).Distinct().Count(), Is.EqualTo(content.Classes.Count(c => c != null)), $"{g.DisplayName}: a row for every class");
        }

        [Test]
        public void TheFirstIngredientsAreGatheredBoughtAndDropped()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var world = new SimulationWorld(config);
            var ingredients = config.Materials.Where(m => m.IsIngredient).ToList();
            Assert.That(ingredients.Count, Is.InRange(18, 20), "ticket 133's thirteen and ticket 171's six that hunted animals drop");
            foreach (var id in new[] { "lemon", "orange", "olive", "wild-fennel", "caper", "almond" })
                Assert.That(ingredients.Single(i => i.Id == id).Gathered, Is.True, $"{id} is gathered");
            var market = config.Shops.Single(s => s.Id == "guild-exchange");
            foreach (var id in new[] { "flour", "salt", "olive-oil", "rice" })
            {
                Assert.That(ingredients.Single(i => i.Id == id).Price, Is.GreaterThan(0), $"{id} has a price");
                Assert.That(market.Stock, Has.Member(id), $"the market sells {id}");
            }
            var races = Content().Races.Where(r => r != null).ToList();
            Assert.That(races.Single(r => r.Id == "beasts").IngredientId, Is.EqualTo("game-meat"));
            Assert.That(races.Single(r => r.Id == "fish-creatures").IngredientId, Is.EqualTo("fish-fillet"));
            Assert.That(races.Single(r => r.Id == "dragon-kin").RareIngredientId, Is.EqualTo("dragon-pepper"));
            foreach (var race in races)
                foreach (var id in new[] { race.IngredientId, race.RareIngredientId }.Where(i => !string.IsNullOrEmpty(i)))
                    Assert.That(world.MaterialById(id)?.IsIngredient, Is.True, $"{race.DisplayName}'s drop {id} is an ingredient");
            // The spots themselves are planned from the continent's gates (the overworld asset sets PlanGatherSpots); IngredientTest covers the planner.
        }

        [Test]
        public void TheFirstMealRecipesAreSixSimpleAndSixStronger()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            new SimulationWorld(config); // every ingredient is a real ingredient, every buff valid

            var simple = config.MealRecipes.Where(r => r.KnownFromStart).ToList();
            var stronger = config.MealRecipes.Where(r => !r.KnownFromStart).ToList();
            Assert.That(simple.Count, Is.EqualTo(6));
            Assert.That(simple.SelectMany(r => r.Buff.Select(b => b.Stat)).Distinct().Count(), Is.EqualTo(6), "one per stat");
            Assert.That(simple.All(r => r.Buff.Count == 1 && r.Buff[0].Amount == 2), Is.True, "+2 to one stat");
            Assert.That(stronger.Count, Is.EqualTo(6));
            Assert.That(stronger.All(r => r.Buff.Count == 2 && r.Buff.All(b => b.Amount == 3) && r.Price > 0), Is.True, "+3 to two stats, and for sale");
            Assert.That(config.Kitchens.SelectMany(k => k.RecipesForSale).Count(), Is.InRange(1, 2), "the guild keeper sells one or two");
        }

        [Test]
        public void EveryPieceHasARecipeAndEveryCraftingMaterialIsUsed()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            new SimulationWorld(config);

            foreach (var piece in config.Gear)
                Assert.That(config.GearRecipes.Any(r => r.OutputGearId == piece.Id), Is.True, $"{piece.Name} has a recipe");
            var used = config.GearRecipes.SelectMany(r => r.Materials).Select(m => m.MaterialId).ToHashSet();
            foreach (var material in config.Materials.Where(m => !m.IsIngredient))
                Assert.That(used, Does.Contain(material.Id), $"{material.Name} is used by a recipe");
            var taught = config.Smiths.SelectMany(s => s.RecipeIds).ToHashSet();
            foreach (var recipe in config.GearRecipes)
                Assert.That(recipe.FoundOnly || taught.Contains(recipe.Id), Is.True, $"{recipe.Id}: a smith teaches it, or it is found only");
        }

        [Test]
        public void TheRecipesOnlyPagesTeachAreTheLegendaryWeaponsAndFourMeals()
        {
            // Ticket 145: a page lies in the overworld for every recipe no smith teaches and no kitchen sells.
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var taught = config.Smiths.SelectMany(s => s.RecipeIds).ToHashSet();
            var sold = config.Kitchens.SelectMany(k => k.RecipesForSale).ToHashSet();
            var gearPages = config.GearRecipes.Where(r => !taught.Contains(r.Id)).ToList();
            var mealPages = config.MealRecipes.Where(r => !r.KnownFromStart && !sold.Contains(r.Id)).ToList();
            Assert.That(gearPages.Count, Is.GreaterThanOrEqualTo(6));
            Assert.That(gearPages.All(r => config.Gear.Single(g => g.Id == r.OutputGearId).Rarity == Rarity.Legendary), Is.True, "stronger than the smiths' own");
            Assert.That(mealPages.Count, Is.EqualTo(4));
        }

        [Test]
        public void EveryClassHasItsOwnKit()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);

            Assert.That(config.Classes.Select(c => c.Id), Is.SupersetOf(new[] { "warrior", "rogue", "archer", "wizard", "monk", "cleric", "warlock", "summoner" }));
            foreach (var c in config.Classes)
            {
                var kit = config.Skills.Where(s => s.ClassId == c.Id).ToArray();
                Assert.That(kit.Length, Is.GreaterThanOrEqualTo(4), $"{c.Id} has skills to learn");
                Assert.That(c.StatsPerLevel.Sum(), Is.GreaterThan(0), $"{c.Id} gains stats each level");
            }
            // Magic belongs to the caster classes (ticket 58 changed ADR 0012's "the Wizard's alone").
            Assert.That(config.Skills.Where(s => s.Tags.Contains("magic")).Select(s => s.ClassId).Distinct(), Is.SubsetOf(new[] { "wizard", "warlock", "cleric" }), "magic is the casters'");

            // Only the Rogue jumps over an enemy: its jump clears the tallest one in the game.
            var tallest = Content().Bosses.Select(b => b.ToDefinition(new System.Collections.Generic.Dictionary<ScriptableObject, EnemyDefinition>()).Height).Max();
            foreach (var c in config.Classes)
            {
                var clears = config.JumpHeight * c.JumpHeightPercent / 100f >= tallest;
                Assert.That(clears, Is.EqualTo(c.Id == "rogue"), $"{c.Id} {(clears ? "clears" : "does not clear")} a {tallest} m boss");
            }
        }

        [Test]
        public void TheGuildsStoreIsInTheHubAndEveryRewardSells()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var world = new SimulationWorld(config);

            var guild = config.Shops.SingleOrDefault(s => s.Id == "guild-exchange");
            Assert.That(guild, Is.Not.Null, "the guild has a store");
            Assert.That(config.Hub.Floor.Contains(guild.Position), Is.True, "in the hub");
            Assert.That((guild.Position - config.Hub.Board).Length, Is.GreaterThan(guild.Radius + config.Hub.BoardRadius), "clear of the board, so E opens one or the other");
            Assert.That(config.Shops.Where(s => s != guild).Select(s => s.SellPercent), Has.All.GreaterThan(guild.SellPercent), "the guild pays the least");
            foreach (var gate in config.Gates)
            foreach (var item in gate.RewardPool)
                Assert.That(item.SellValue, Is.GreaterThan(0), $"{item.Id} in {gate.Id} sells for something");
            Assert.That(world.Shops.Count, Is.EqualTo(config.Shops.Count));
        }

        [Test]
        public void SkillAndModifierIdsAreUnique()
        {
            var content = Content();

            Assert.That(content.Skills.Select(s => s.Id), Is.Unique);
            Assert.That(content.Modifiers.Select(m => m.Id), Is.Unique);
        }

        [Test]
        public void ItemIdsAreUniqueAcrossModifiersAndGear()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var modifierAssets = Content().Modifiers.Select(m => m.ToDefinition());

            var ids = modifierAssets.Select(m => m.Id)
                .Concat(config.Gear.Select(g => g.Id))
                .Concat(config.Gear.SelectMany(g => g.Modifiers).Select(m => m.Id));
            Assert.That(ids, Is.Unique, "saves and snapshots name items by id");
        }

        [Test]
        public void EveryRoleFindsGearInTheFirstGate()
        {
            var config = new SimulationConfig();
            Content().ApplyTo(config);
            var pool = config.Gates[0].RewardPool.OfType<GearDefinition>().ToList();

            Assert.That(pool, Is.Not.Empty);
            foreach (var role in new[] { HunterSystem.Netcode.CompanionRole.Tank, HunterSystem.Netcode.CompanionRole.Marksman, HunterSystem.Netcode.CompanionRole.Caster })
                Assert.That(pool.Any(g => HunterSystem.Netcode.CompanionRoles.GearScore(role, g) > 0), Is.True, $"something for the {role}");
        }
    }
}
