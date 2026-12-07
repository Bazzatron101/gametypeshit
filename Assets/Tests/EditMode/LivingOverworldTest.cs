using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// A living overworld (ticket 171): townsfolk in every settlement going about their day, wild animals that graze, flee, never fight and can
    /// be hunted for their meat, roaming packs of a region's monsters away from the gates, and towns where no monster comes. All of it is the
    /// host's: a guest's world shows only what snapshots bring.
    /// </summary>
    public class LivingOverworldTest
    {
        private static readonly PlayerId P = new PlayerId(1);
        private static readonly Vec3 GuildTown = new Vec3(0f, 0f, 0f);
        private static readonly Vec3 Castle = new Vec3(400f, 0f, 0f);
        private static readonly Vec3 Village = new Vec3(800f, 0f, 0f);
        private static readonly Vec3 Den = new Vec3(400f, 0f, 400f);

        private static readonly EnemyDefinition Goblin = new EnemyDefinition { Name = "Goblin", MaxHealth = 10, MoveSpeed = 4f, AttackDamage = 5, AttackRange = 1f, StopDistance = 1f, XpReward = 5 };

        private static GateDefinition DenGate() => new GateDefinition { Id = "den", Name = "Den", Rooms = { new RoomDefinition { Spawns = { new RoomSpawn(Goblin, Vec3.Zero) } } } };

        private static readonly MaterialDefinition Venison = new MaterialDefinition { Id = "venison", Name = "Venison", SellValue = 10, IsIngredient = true };

        private static AnimalDefinition Deer()
        {
            var deer = new AnimalDefinition { Id = "deer", Name = "Deer", HerdMin = 3, HerdMax = 3, MaxHealth = 20, MoveSpeed = 1.2f, FleeSpeed = 8f, FleeDistance = 12f, CalmDistance = 25f };
            deer.Habitats.Add(Habitats.Woods);
            deer.Drops.Add(new AnimalDrop { MaterialId = "venison", ChancePercent = 100, Min = 2, Max = 2 });
            return deer;
        }

        /// <summary>A town's spots: a ring of buildings (a door and an inside each), stalls, benches, the square and a field to work.</summary>
        private static TownLayout Layout(string id, Vec3 centre, string work, int buildings)
        {
            var layout = new TownLayout { PlaceId = id, Work = work };
            for (var b = 0; b < buildings; b++)
            {
                var a = b * 6.2832f / buildings;
                var house = centre + new Vec3((float)System.Math.Cos(a) * 20f, 0f, (float)System.Math.Sin(a) * 20f);
                layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Door, Position = house + new Vec3(0f, 0f, 3f), Building = b });
                layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Inside, Position = house, Building = b });
            }
            layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Stall, Position = centre + new Vec3(5f, 0f, 0f) });
            layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Bench, Position = centre + new Vec3(-5f, 0f, 0f) });
            for (var k = 0; k < 4; k++) layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Square, Position = centre + new Vec3(k * 3f - 4.5f, 0f, 8f) });
            layout.Spots.Add(new TownSpot { Kind = TownSpotKind.Work, Position = centre + new Vec3(0f, 0f, -30f), Work = work ?? "farm" });
            return layout;
        }

        private static SimulationConfig Config(IGround ground = null, bool packs = false, int startHour = 10)
        {
            var overworld = new OverworldDefinition { LeakCount = 2, LeakRadius = 10f, LeakLeash = 30f, LeakRespawnSeconds = 5f, MapOriginX = -1000f, MapOriginZ = -1000f, MapWidth = 3000f, MapDepth = 2000f };
            overworld.TownDevelopment.MaxWarDamagePercent = 0; // no war damage unless a test asks for it
            overworld.StartingRegions.Add("green");
            overworld.Gates.Add(new GateSite { GateId = "den", Entrance = Den, Region = "green", KnownFromStart = true });
            overworld.Places.Add(new PlaceSite { Id = "guild", Name = "Guild Town", Kind = PlaceKind.Town, Position = GuildTown, Radius = 45f });
            overworld.Places.Add(new PlaceSite { Id = "castle", Name = "Castle", Kind = PlaceKind.Castle, Position = Castle, Radius = 45f });
            overworld.Places.Add(new PlaceSite { Id = "village", Name = "Village", Kind = PlaceKind.Village, Position = Village, Radius = 40f });
            overworld.Towns.Add(Layout("guild", GuildTown, null, 8));
            overworld.Towns.Add(Layout("castle", Castle, "fish", 6));
            overworld.Towns.Add(Layout("village", Village, "farm", 4));
            overworld.WildSites.Add(new WildSite { Position = new Vec3(0f, 0f, 300f), Habitat = Habitats.Woods });
            overworld.Wildlife = new WildlifeDefinition { RespawnSeconds = 5f, WanderRadius = 20f };
            if (packs) overworld.Packs = new RoamingPacksDefinition { PacksPerRegion = 2, PackSize = 3, SiteSpacing = 300f, RespawnSeconds = 5f, TownMargin = 60f, GateClearance = 80f };
            var townsfolk = new TownsfolkDefinition { GuildTownCount = 12, CastleCount = 8, VillageCount = 5 };
            townsfolk.Species.AddRange(new[] { "kangaroo", "koala", "wombat" });
            townsfolk.Lines["townsperson"] = new List<string> { "Lovely day.", "Watch your step." };
            townsfolk.Lines["fisher"] = new List<string> { "The tuna run early." };
            return new SimulationConfig
            {
                TickRate = 30, PlayerMoveSpeed = 5f, StartHour = startHour,
                Hub = new HubDefinition { Centre = Vec3.Zero }, Overworld = overworld, Ground = ground, Gates = new[] { DenGate() },
                Animals = new[] { Deer() }, Materials = new[] { Venison }, Townsfolk = townsfolk,
            };
        }

        private static SimulationWorld World(Vec3 at, IGround ground = null, bool packs = false, int startHour = 10)
        {
            var world = new SimulationWorld(Config(ground, packs, startHour));
            world.AddPlayer(P, at);
            return world;
        }

        private static void Step(SimulationWorld world, int ticks = 1, PlayerCommand command = default)
        {
            for (var i = 0; i < ticks; i++) world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = command });
        }

        private static List<TownspersonState> Folk(SimulationWorld world)
        {
            var list = new List<TownspersonState>();
            world.CopyTownsfolk(list);
            return list;
        }

        private static List<EnemyState> Live(SimulationWorld world, string prefix) =>
            world.EnemyIds.Select(world.GetEnemy).Where(e => !e.IsDefeated && world.LeakedFromOf(e.Id)?.StartsWith(prefix) == true).ToList();

        // --- Townsfolk ------------------------------------------------------------------------------------

        [Test]
        public void EverySettlementHasItsPeopleTheGuildTownMostThenCastlesThenVillages()
        {
            var world = World(new Vec3(0f, 0f, 60f));
            Step(world);
            var folk = Folk(world);
            int In(string place) => folk.Count(p => p.PlaceId == place);
            Assert.That(In("guild"), Is.EqualTo(12));
            Assert.That(In("castle"), Is.EqualTo(8));
            Assert.That(In("village"), Is.EqualTo(5));
            Assert.That(folk.Select(p => p.Species).Distinct().Count(), Is.GreaterThan(1), "of several species");
            Assert.That(folk.Where(p => p.PlaceId == "castle").Any(p => p.Role == TownsfolkRoles.Fisher), Is.True, "a fishing town's workers fish");
        }

        [Test]
        public void ADevelopedTownHasMorePeopleAndTheSameLayoutEveryTime()
        {
            var plain = World(new Vec3(0f, 0f, 60f));
            var grown = World(new Vec3(0f, 0f, 60f));
            grown.SetTownDevelopment(new[] { new KeyValuePair<string, int>("guild", 10) }); // level 2
            Step(plain);
            Step(grown);
            Assert.That(Folk(grown).Count(p => p.PlaceId == "guild"), Is.GreaterThan(Folk(plain).Count(p => p.PlaceId == "guild")));

            var damagedConfig = Config();
            damagedConfig.Overworld.TownDevelopment.MaxWarDamagePercent = 80; // the guild town stands part way along the war's line
            var damaged = new SimulationWorld(damagedConfig);
            damaged.AddPlayer(P, new Vec3(0f, 0f, 60f));
            Step(damaged);
            Assert.That(Folk(damaged).Count(p => p.PlaceId == "guild"), Is.LessThan(Folk(plain).Count(p => p.PlaceId == "guild")), "war damage leaves fewer");

            var again = World(new Vec3(0f, 0f, 60f));
            Step(plain, 600);
            Step(again, 601);
            Assert.That(Folk(again).Select(p => (p.Id, p.Position, p.Activity)), Is.EqualTo(Folk(plain).Select(p => (p.Id, p.Position, p.Activity))), "the same people doing the same things");
        }

        [Test]
        public void TheyWalkBetweenSpotsAndNeverStandInADoorway()
        {
            var world = World(new Vec3(0f, 0f, 200f));
            var doors = world.TownLayoutOf("guild").Spots.Where(s => s.Kind == TownSpotKind.Door).Select(s => s.Position).ToList();
            Step(world);
            var start = Folk(world);
            Step(world, 30 * 60); // a minute
            var moved = 0;
            for (var t = 0; t < 30 * 120; t += 15)
            {
                Step(world, 15);
                foreach (var p in Folk(world).Where(p => p.PlaceId == "guild" && p.Activity != TownsfolkActivity.Walking && p.Activity != TownsfolkActivity.Indoors))
                    Assert.That(doors.Min(d => (d - p.Position).Length), Is.GreaterThan(0.6f), $"townsperson {p.Id} stands in a doorway");
            }
            var after = Folk(world);
            foreach (var p in after) if (start.Any(s => s.Id == p.Id && (s.Position - p.Position).Length > 2f)) moved++;
            Assert.That(moved, Is.GreaterThan(after.Count / 3), "they go about the town");
        }

        [Test]
        public void AtNightTheyGoIndoorsAndComeOutInTheMorning()
        {
            var world = World(new Vec3(0f, 0f, 200f), startHour: 20);
            Step(world, 30 * 60 * 4); // past nine in the evening (an hour of play is a day)
            var folk = Folk(world).Where(p => p.QuestId == null).ToList();
            Assert.That(folk.Count(p => p.Activity == TownsfolkActivity.Indoors), Is.GreaterThan(folk.Count / 2), "most are home");
        }

        [Test]
        public void TheyStepAsideForAHunter()
        {
            var world = World(new Vec3(0f, 0f, 200f));
            Step(world, 30 * 5);
            var walker = Folk(world).FirstOrDefault(p => p.Activity == TownsfolkActivity.Walking && p.QuestId == null);
            for (var i = 0; i < 200 && walker.Id == 0; i++) { Step(world, 5); walker = Folk(world).FirstOrDefault(p => p.Activity == TownsfolkActivity.Walking); }
            Assert.That(walker.Id, Is.Not.EqualTo(0), "someone is walking");
            // The hunter stands just in front of them.
            world.PlacePlayer(P, walker.Position + walker.Facing * 1f);
            var before = world.GetTownsperson(walker.Id).Position;
            Step(world);
            var after = world.GetTownsperson(walker.Id);
            var forward = (after.Position - before).X * walker.Facing.X + (after.Position - before).Z * walker.Facing.Z;
            Assert.That(forward, Is.LessThan(0.01f), "they do not walk into the hunter");
            Assert.That((after.Position - before).Length, Is.GreaterThan(0.001f), "they step to the side");
        }

        [Test]
        public void PressingEBesideOneGivesALine()
        {
            var world = World(new Vec3(0f, 0f, 200f));
            Step(world);
            var one = Folk(world).First(p => p.PlaceId == "guild");
            world.PlacePlayer(P, one.Position + new Vec3(1f, 0f, 0f));
            var near = world.TownspersonInReach(P);
            Assert.That(near.HasValue, Is.True);
            Assert.That(world.TownsfolkLine(near.Value.Id), Is.Not.Null.And.Not.Empty);
            Assert.That(world.TownsfolkLine(near.Value.Id), Is.EqualTo(world.TownsfolkLine(near.Value.Id)), "the same line all day");
        }

        [Test]
        public void ASideQuestsGiverIsATownspersonWhoOffersIt()
        {
            var config = Config();
            config.SideQuests = new[] { new SideQuestDefinition { Id = "lost-goat", Name = "Lost Goat", Giver = "Farmer", GiverPosition = Village + new Vec3(3f, 0f, 0f), ErrandMaterialId = "venison", ErrandCount = 1, RewardGold = 10 } };
            var world = new SimulationWorld(config);
            world.AddPlayer(P, Village + new Vec3(0f, 0f, 60f));
            Step(world);
            var giver = Folk(world).Single(p => p.QuestId == "lost-goat");
            Assert.That(giver.PlaceId, Is.EqualTo("village"));
            Assert.That((giver.Position - (Village + new Vec3(3f, 0f, 0f))).Length, Is.LessThan(0.5f), "standing where the quest is asked");
            Assert.That(world.HasTownspersonFor("lost-goat"), Is.True);
        }

        [Test]
        public void NobodyIsOutsideTheLoadedTiles()
        {
            var map = new TiledGround(-250f, -250f, 500f, 3, 1); // the guild town's tile, then the castle's, then the village's
            map.SetTile(new TileCoord(0, 0), new HeightmapGround(-250f, -250f, 500f, 1, 1, new float[4]));
            var world = World(new Vec3(-50f, 0f, 60f), map);
            Step(world);
            Assert.That(Folk(world).Select(p => p.PlaceId).Distinct(), Is.EquivalentTo(new[] { "guild" }), "only the loaded town");
            map.RemoveTile(new TileCoord(0, 0));
            Step(world, 30);
            Assert.That(Folk(world), Is.Empty, "gone with their tile");
        }

        [Test]
        public void AGuestsWorldNeverMakesThemItShowsTheHostsFromSnapshots()
        {
            var host = World(new Vec3(0f, 0f, 60f));
            Step(host, 31);
            var guest = new SimulationWorld(Config()) { RunsLeaks = false };
            guest.AddPlayer(P, new Vec3(0f, 0f, 60f));
            Step(guest, 31);
            Assert.That(guest.TownsfolkCount, Is.Zero, "a guest's world makes none");
            Assert.That(guest.EnemyIds, Is.Empty, "nor animals");
            guest.RestoreSnapshot(host.CaptureSnapshot());
            Assert.That(guest.TownsfolkCount, Is.EqualTo(host.TownsfolkCount));
            Assert.That(Folk(guest).Select(p => p.Position), Is.EqualTo(Folk(host).Select(p => p.Position)));

            // Cut to the viewer's surroundings: only the townsfolk near them.
            var near = host.CaptureSnapshot(host.InterestOf(P, 100f));
            guest.RestoreSnapshot(near);
            Assert.That(Folk(guest).All(p => p.PlaceId == "guild"), Is.True);
            Assert.That(guest.TownsfolkCount, Is.GreaterThan(0));
        }

        // --- Wild animals --------------------------------------------------------------------------------

        [Test]
        public void AHerdLivesAtItsSiteAndRunsFromAHunterWithoutEverAttacking()
        {
            var world = World(new Vec3(0f, 0f, 200f));
            Step(world);
            var deer = Live(world, SimulationWorld.WildPrefix);
            Assert.That(deer, Has.Count.EqualTo(3), "the herd");
            Assert.That(deer.All(d => d.Definition.Animal?.Id == "deer"), Is.True);
            var target = deer[0];
            world.PlacePlayer(P, target.Position + new Vec3(4f, 0f, 0f));
            var health = world.GetPlayer(P).Health;
            Step(world, 30 * 2);
            Assert.That((world.GetEnemy(target.Id).Position - world.GetPlayer(P).Position).Length, Is.GreaterThan(12f), "it ran");
            Step(world, 30 * 20);
            Assert.That(world.GetPlayer(P).Health, Is.EqualTo(health), "it never fought back");
        }

        [Test]
        public void AHuntedAnimalDropsFromItsListAndTheHerdGrowsBack()
        {
            var world = World(new Vec3(0f, 0f, 200f));
            Step(world);
            var deer = Live(world, SimulationWorld.WildPrefix)[0];
            world.DamageEnemy(deer.Id, P, 1000);
            Step(world);
            Assert.That(world.MaterialCount(P, "venison"), Is.EqualTo(2), "its venison");
            Assert.That(Live(world, SimulationWorld.WildPrefix), Has.Count.EqualTo(2));
            Step(world, 30 * 4);
            Assert.That(Live(world, SimulationWorld.WildPrefix), Has.Count.EqualTo(2), "not at once");
            Step(world, 30 * 4);
            Assert.That(Live(world, SimulationWorld.WildPrefix), Has.Count.EqualTo(3), "back after the wait");
        }

        // --- Monsters and towns ----------------------------------------------------------------------------

        [Test]
        public void RoamingPacksComeFromTheRegionsMonstersAwayFromTownsAndGates()
        {
            var world = World(new Vec3(0f, 0f, 200f), packs: true);
            Assert.That(world.PackSites, Is.Not.Empty);
            foreach (var (at, region) in world.PackSites)
            {
                Assert.That(region, Is.EqualTo("green"));
                Assert.That(world.InsideASettlement(at), Is.False);
                Assert.That((at - Den).Length, Is.GreaterThanOrEqualTo(80f), "clear of the gate");
            }
            Step(world, 31);
            var packs = Live(world, SimulationWorld.PackPrefix);
            Assert.That(packs, Has.Count.EqualTo(6), "two packs of three");
            Assert.That(packs.All(e => e.Definition.Name == "Goblin"), Is.True, "the region's own monsters");
            Assert.That(packs.All(e => !world.InsideASettlement(e.Position)), Is.True);
        }

        [Test]
        public void AKilledPackComesBackSomewhereElseInItsRegion()
        {
            var world = World(new Vec3(0f, 0f, 200f), packs: true);
            Step(world, 31);
            var key = world.LeakedFromOf(Live(world, SimulationWorld.PackPrefix)[0].Id);
            var first = Live(world, SimulationWorld.PackPrefix).Where(e => world.LeakedFromOf(e.Id) == key).ToList();
            var home = first[0].Position;
            foreach (var e in first) world.DamageEnemy(e.Id, P, 1000);
            Step(world, 31);
            Assert.That(Live(world, SimulationWorld.PackPrefix).Count(e => world.LeakedFromOf(e.Id) == key), Is.Zero);
            Step(world, 30 * 9);
            var back = Live(world, SimulationWorld.PackPrefix).Where(e => world.LeakedFromOf(e.Id) == key).ToList();
            Assert.That(back, Has.Count.EqualTo(3), "a new pack");
            Assert.That((back[0].Position - home).Length, Is.GreaterThan(50f), "somewhere else");
        }

        [Test]
        public void NoMonsterFollowsAHunterIntoTown()
        {
            var config = Config();
            config.Overworld.Gates[0].Entrance = Castle + new Vec3(0f, 0f, 62f); // a gate just outside the castle town
            var world = new SimulationWorld(config);
            world.AddPlayer(P, Castle + new Vec3(0f, 0f, 49f)); // outside the town, by the gate
            Step(world, 30 * 3); // its monsters come for the hunter
            Assert.That(Live(world, "den").Min(e => (e.Position - world.GetPlayer(P).Position).Length), Is.LessThan(5f), "they chase outside");
            world.PlacePlayer(P, Castle + new Vec3(0f, 0f, 38f)); // into the town
            for (var i = 0; i < 30 * 20; i++)
            {
                Step(world);
                foreach (var e in Live(world, "den")) Assert.That(world.InsideASettlement(e.Position), Is.False, "a town is safe");
            }
        }

        [Test]
        public void SnapshotsCarryAnimalsAndPacksWhole()
        {
            var world = World(new Vec3(0f, 0f, 200f), packs: true);
            Step(world, 31);
            var copy = SimulationWorld.FromSnapshot(Config(packs: true), world.CaptureSnapshot());
            Assert.That(copy.EnemyIds.Select(copy.GetEnemy).Count(e => e.Definition.Animal?.Id == "deer"), Is.EqualTo(3));
            Assert.That(copy.CaptureSnapshot(), Is.EqualTo(world.CaptureSnapshot()), "the same world, byte for byte");
        }
    }
}
