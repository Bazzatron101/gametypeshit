using System.Collections;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The overworld test patch in the real scene (tickets 39 and 40): the simulation walks on the streamed
    /// ground, every tile shows a far version and the tiles near players their full one, the host loads the
    /// tiles around every player and drops the rest, the Unity Terrain editing surface is hidden, and
    /// walking near the hidden gate finds it.
    /// </summary>
    public class OverworldPatchSceneTest
    {
        private SimulationRunner _runner;

        [UnitySetUp]
        public IEnumerator HostOnThePatch()
        {
            TestSaves.UseFreshFolder();
            yield return SceneManager.LoadSceneAsync("OverworldPatch", LoadSceneMode.Single);
            yield return null;
            _runner = Object.FindAnyObjectByType<SimulationRunner>();
            _runner.Autosave.Enabled = false;
            _runner.StartHost(new SimulatedNetwork(0).HostEndpoint, id => JoinPoint.For(_runner.World, id, Vec3.Zero));
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSimulationWalksOnTheStreamedGroundThatPlayersSee()
        {
            var world = _runner.World;
            Assert.That(world.InOverworld, Is.True);
            Assert.That(world.Ground, Is.InstanceOf<TiledGround>());

            var scene = Object.FindAnyObjectByType<OverworldScene>();
            Assert.That(scene.Shown, Is.Not.Null, "the shown ground is built when the scene loads");
            Assert.That(scene.Shown.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.name == "Far"), Is.EqualTo(16), "every tile has a far version");
            Assert.That(Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None), Is.Empty, "the editing surface is hidden");

            var me = _runner.LocalPlayerId.Value;
            var ground = scene.Ground;
            Assert.That(scene.ShownNear, Has.Member(ground.TileAt(world.GetPlayer(me).Position)), "the tile underfoot is shown in full");

            world.PlacePlayer(me, new Vec3(-180f, 0f, 160f)); // the hilltop
            yield return new WaitForSeconds(0.5f); // its tile streams in
            var at = world.GetPlayer(me).Position;
            Assert.That(ground.IsLoaded(ground.TileAt(at)), Is.True);
            Assert.That(at.Y, Is.GreaterThan(40f));
            Assert.That(at.Y, Is.EqualTo(world.Ground.HeightAt(at)).Within(1e-3f), "standing on the ground");
        }

        /// <summary>
        /// Ticket 173's see-through mountains: on Medium (GPU occlusion culling on, ticket 170) a camera at a slope's foot looking up still
        /// draws the slope's tile. Every ground tile is kept out of the GPU Resident Drawer (it carries a property block), so its occlusion
        /// culling cannot drop it. With a graphics device the camera renders and the tile must come out visible.
        /// </summary>
        [UnityTest]
        public IEnumerator OnMediumASlopesTileIsDrawnFromItsFoot()
        {
            var level = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(1, true); // Medium
            try
            {
                var world = _runner.World;
                var scene = Object.FindAnyObjectByType<OverworldScene>();
                var me = _runner.LocalPlayerId.Value;
                world.PlacePlayer(me, new Vec3(-250f, 0f, 90f)); // at the foot of Lookout Hill, which rises to the north-east
                yield return new WaitForSeconds(0.5f);
                var tile = scene.Ground.TileAt(new Vec3(-180f, 0f, 160f));
                Assert.That(scene.ShownNear, Has.Member(tile), "the hill's tile is up in full");
                var tiles = scene.Shown.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "Near" || r.name == "Far").ToList();
                Assert.That(tiles, Is.Not.Empty);
                Assert.That(tiles.All(r => r.HasPropertyBlock()), Is.True, "every ground tile is left out of the GPU Resident Drawer");

                var near = tiles.First(r => r.name == "Near" && r.transform.parent.name == $"Tile {tile.X},{tile.Z}");
                Assert.That(near.enabled && near.gameObject.activeInHierarchy, Is.True);
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break; // batch mode without graphics renders nothing

                var foot = world.GetPlayer(me).Position;
                var follow = Object.FindAnyObjectByType<ThirdPersonCamera>();
                if (follow != null) follow.enabled = false; // the camera stays where the test puts it
                var camera = Camera.main;
                camera.transform.position = new Vector3(foot.X, foot.Y + 1.7f, foot.Z);
                camera.transform.LookAt(new Vector3(-180f, world.Ground.HeightAt(new Vec3(-180f, 0f, 160f)), 160f));
                var target = new RenderTexture(640, 360, 24);
                camera.targetTexture = target; // batch mode draws no frames of its own: the camera renders a few here
                for (var i = 0; i < 4; i++) { yield return null; camera.Render(); } // the culler works from earlier frames' depth
                camera.targetTexture = null;
                Object.Destroy(target);
                Assert.That(near.isVisible, Is.True, "the slope is drawn, not culled away");
            }
            finally { QualitySettings.SetQualityLevel(level, true); }
        }

        /// <summary>Ticket 173: a tile streams in at the 1 m close-up cell, built off the main thread, without errors.</summary>
        [UnityTest]
        public IEnumerator ATileStreamsInAtOneMetre()
        {
            var level = QualitySettings.GetQualityLevel();
            QualitySettings.SetQualityLevel(2, true); // High: the finest close-up cell
            try
            {
                var world = _runner.World;
                var scene = Object.FindAnyObjectByType<OverworldScene>();
                var me = _runner.LocalPlayerId.Value;
                var at = new Vec3(380f, 0f, 380f); // the far corner, not loaded at the start
                world.PlacePlayer(me, at); // the camera follows the hunter there
                var tile = scene.Ground.TileAt(at);
                var started = Time.realtimeSinceStartup;
                while (!(scene.TileCells.TryGetValue(tile, out var c) && c < 1.01f) && Time.realtimeSinceStartup - started < 10f) yield return null;
                Assert.That(scene.TileCells.TryGetValue(tile, out var cell), Is.True, "the tile loaded");
                Assert.That(cell, Is.LessThan(1.01f), "drawn at the close-up cell");
                var near = scene.Shown.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "Near" && f.transform.parent.name == $"Tile {tile.X},{tile.Z}");
                Assert.That(near.sharedMesh.vertexCount, Is.GreaterThan(256 * 256), "a vertex for every ground sample");
                LogAssert.NoUnexpectedReceived();
            }
            finally { QualitySettings.SetQualityLevel(level, true); }
        }

        /// <summary>Ticket 171: the town has its townsfolk, drawn round the camera, and the land its wild animals, dressed as animals.</summary>
        [UnityTest]
        public IEnumerator TheTownHasItsPeopleAndTheLandItsAnimals()
        {
            var world = _runner.World;
            for (var i = 0; i < 60 && world.TownsfolkCount == 0; i++) yield return null;
            Assert.That(world.TownsfolkCount, Is.GreaterThan(10), "the guild town's people are out");
            yield return null;
            var view = Object.FindAnyObjectByType<TownsfolkView>();
            Assert.That(view, Is.Not.Null);
            Assert.That(view.DrawnCount, Is.GreaterThan(0), "and drawn");
            var animals = world.EnemyIds.Select(world.GetEnemy).Where(e => e.Definition.Animal != null).ToList();
            Assert.That(animals, Is.Not.Empty, "wild animals near the town");
            Assert.That(animals.All(a => !world.InsideASettlement(a.Position)), Is.True, "none in the town");
        }

        /// <summary>Ticket 172: a hunter inside a guild town building has its roof hidden and its walls cut down; outside again, both are back.</summary>
        [UnityTest]
        public IEnumerator InsideABuildingItsRoofHides()
        {
            var world = _runner.World;
            var scene = Object.FindAnyObjectByType<OverworldScene>();
            var buildings = scene.Overworld.Buildings;
            var index = Enumerable.Range(0, buildings.Count).First(i => buildings[i] != null && Interiors.IsEnterable(buildings[i].role) && buildings[i].settlement == "Guild town");
            var b = buildings[index];
            var plan = Interiors.PlanFor(b.role, SettlementTrade.Auto, b.footprint, Interiors.IdOf(b));
            var inside = Interiors.ToWorld(b, plan.Inside);
            var me = _runner.LocalPlayerId.Value;
            world.PlacePlayer(me, new Vec3(inside.x, 0f, inside.y));
            Assert.That(world.Ground.IsWalkable(world.GetPlayer(me).Position), Is.True, "the floor can be stood on");
            yield return null;
            yield return null;
            Assert.That(scene.Interiors.CutAway, Has.Member(index), "cut away");
            Assert.That(scene.Interiors.RoofOf(index).enabled, Is.False, "its roof is hidden");

            var front = Interiors.ToWorld(b, new Vector2(0f, b.footprint.y / 2f + 4f));
            world.PlacePlayer(me, new Vec3(front.x, 0f, front.y));
            var follow = Object.FindAnyObjectByType<ThirdPersonCamera>();
            if (follow != null) follow.enabled = false;
            Camera.main.transform.position = new Vector3(front.x, b.position.y + 30f, front.y);
            yield return null;
            yield return null;
            Assert.That(scene.Interiors.CutAway, Has.No.Member(index));
            Assert.That(scene.Interiors.RoofOf(index).enabled, Is.True, "back on once outside");
        }

        /// <summary>Ticket 172: a business in the guild town has its keeper at the counter, and its screen sells at its price.</summary>
        [UnityTest]
        public IEnumerator AShopkeeperSellsThroughTheShopScreen()
        {
            var world = _runner.World;
            for (var i = 0; i < 60 && world.TownsfolkCount == 0; i++) yield return null;
            var shop = world.Shops.First(s => s.Business && s.Id.StartsWith("Guild town/") && s.Wares.Any(w => world.MaterialById(w) != null || world.PotionById(w) != null || world.FoodById(w) != null));
            var folk = new System.Collections.Generic.List<TownspersonState>();
            world.CopyTownsfolk(folk);
            Assert.That(folk.Any(p => p.ShopId == shop.Id), Is.True, "its shopkeeper is out");
            var me = _runner.LocalPlayerId.Value;
            world.SetGoldForTesting(me, 1000);
            world.PlacePlayer(me, shop.Position);
            yield return new WaitForSeconds(0.2f);
            Assert.That(world.ShopIsOpen(shop), Is.True, "open by day");
            var panel = Object.FindAnyObjectByType<ShopPanel>();
            Assert.That(panel, Is.Not.Null, "every overworld has the shop screen");
            Assert.That(panel.InReach?.Id, Is.EqualTo(shop.Id));
            panel.SetOpen(true);
            var ware = shop.Wares.First(w => world.MaterialById(w) != null || world.PotionById(w) != null || world.FoodById(w) != null);
            var price = world.WarePrice(shop, ware);
            panel.BuyWare(ware); // the screen's Buy button
            yield return new WaitForSeconds(0.3f);
            Assert.That(world.GetPlayer(me).Gold, Is.EqualTo(1000 - price), "its own price");
            var have = world.MaterialById(ware) != null ? world.MaterialCount(me, ware) : world.PotionById(ware) != null ? world.PotionCount(me, ware) : world.FoodCount(me, ware);
            Assert.That(have, Is.EqualTo(1), "in the bag");
            panel.SetOpen(false);
        }

        [UnityTest]
        public IEnumerator TheHostLoadsTheTilesAroundEveryPlayerAndDropsTheRest()
        {
            var world = _runner.World;
            var scene = Object.FindAnyObjectByType<OverworldScene>();
            var ground = scene.Ground;
            scene.SetRadii(50f, 100f);
            var me = _runner.LocalPlayerId.Value;
            var far = new PlayerId(99); // another player, far across the patch
            world.PlacePlayer(me, new Vec3(-440f, 0f, -100f));
            world.AddPlayer(far, new Vec3(440f, 0f, 440f));
            yield return new WaitForSeconds(1f);

            var mine = ground.TileAt(world.GetPlayer(me).Position);
            var theirs = ground.TileAt(world.GetPlayer(far).Position);
            Assert.That(ground.IsLoaded(mine), Is.True, "my tile");
            Assert.That(ground.IsLoaded(theirs), Is.True, "and theirs, across the map, on the host");
            Assert.That(ground.IsLoaded(new TileCoord(2, 1)), Is.False, "nothing in between");
            Assert.That(scene.ShownNear, Has.Member(theirs));

            world.PlacePlayer(far, new Vec3(-440f, 0f, -60f)); // they come over to me
            yield return new WaitForSeconds(1f);
            Assert.That(ground.IsLoaded(theirs), Is.False, "their old tile is dropped");
            Assert.That(scene.ShownNear, Has.No.Member(theirs));
        }

        [UnityTest]
        public IEnumerator WalkingNearTheHiddenGateFindsIt()
        {
            var world = _runner.World;
            var me = _runner.LocalPlayerId.Value;
            Assert.That(world.IsGateFound("goblin-warren"), Is.True, "the warren is known from the start");
            Assert.That(world.IsGateFound("thornwood-hollow"), Is.False, "hidden at first");

            var site = world.Overworld.SiteOf("thornwood-hollow");
            world.PlacePlayer(me, site.Entrance + new Vec3(-5f, 0f, 0f));
            yield return new WaitForSeconds(0.25f); // a few simulation ticks

            Assert.That(world.GetPlayer(me).Position.X, Is.EqualTo(site.Entrance.X - 5f).Within(0.5f), "still standing by the gate");
            Assert.That(world.IsGateFound("thornwood-hollow"), Is.True, "found by standing near it");
            Assert.That(world.GateEntranceNear(me)?.GateId, Is.Null.Or.EqualTo("thornwood-hollow"));
        }

        [UnityTest]
        public IEnumerator AHunterGetsOnAMountInTheTownAndIsDrawnRiding()
        {
            var world = _runner.World;
            var me = _runner.LocalPlayerId.Value;
            world.GrantMount(me); // what F2 does
            yield return new WaitForSeconds(0.1f);
            Assert.That(world.GetPlayer(me).HasMount, Is.True);

            _runner.RequestToggleMount(me); // what R does
            yield return new WaitForSeconds(0.1f);

            Assert.That(world.GetPlayer(me).IsMounted, Is.True, "riding, in the town where a hunter starts");
            var view = Object.FindObjectsByType<PlayerView>(FindObjectsSortMode.None).First(v => v.PlayerId.Equals(me));
            var mount = view.transform.Find("Mount");
            Assert.That(mount != null && mount.gameObject.activeSelf, Is.True, "the rider is drawn on a horse (ticket 156)");

            _runner.RequestToggleMount(me);
            yield return new WaitForSeconds(0.1f);
            Assert.That(world.GetPlayer(me).IsMounted, Is.False, "R again gets off");
        }

        [UnityTest]
        public IEnumerator TheHorsesCoatIsPickedOnceAndTheHorseTakesItsColour()
        {
            var world = _runner.World;
            var me = _runner.LocalPlayerId.Value;
            var picker = Object.FindAnyObjectByType<HorsePicker>();
            Assert.That(picker, Is.Not.Null, "every scene with a runner can ask for the coat (ticket 156)");
            Assert.That(picker.IsOpen, Is.False, "no horse yet, nothing to ask");
            world.GrantMount(me);
            yield return new WaitForSeconds(0.2f);
            Assert.That(picker.IsOpen, Is.True, "a horse and no coat: asked");

            picker.Choose(3);
            yield return new WaitForSeconds(0.2f);
            Assert.That(world.GetPlayer(me).HorseCoat, Is.EqualTo(3));
            Assert.That(picker.IsOpen, Is.False, "asked once");

            _runner.RequestToggleMount(me);
            yield return new WaitForSeconds(0.2f);
            var view = Object.FindObjectsByType<PlayerView>(FindObjectsSortMode.None).First(v => v.PlayerId.Equals(me));
            var body = view.transform.Find("Mount/Body_AI");
            Assert.That(body, Is.Not.Null, "the greybox horse is drawn");
            var block = new MaterialPropertyBlock();
            body.GetComponent<Renderer>().GetPropertyBlock(block);
            var drawn = block.GetColor("_BaseColor");
            var coat = HorseCoats.Colour(3);
            Assert.That(new[] { drawn.r, drawn.g, drawn.b }, Is.EqualTo(new[] { coat.r, coat.g, coat.b }).Within(0.001f), "in the coat's colour");
        }

        [UnityTest]
        public IEnumerator APetOutFollowsTheHunterAndTheWildOnesAreDrawn()
        {
            var world = _runner.World;
            var me = _runner.LocalPlayerId.Value;
            Assert.That(Object.FindAnyObjectByType<PetView>(), Is.Not.Null, "every scene with a runner draws pets (ticket 157)");
            Assert.That(Object.FindAnyObjectByType<PetMenu>(), Is.Not.Null);
            Assert.That(world.GivePetAndSetOut(me, "kangaroo"), Is.True);
            yield return new WaitForSeconds(0.3f);

            var pet = GameObject.Find("Pet kangaroo_AI");
            Assert.That(pet, Is.Not.Null, "the pet out is drawn behind the hunter");
            Assert.That(pet.activeSelf, Is.True);
            Assert.That(GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).Count(t => t.name.StartsWith("Wild pet ")), Is.EqualTo(world.WildPets.Count), "each wild pet stands in the world");

            world.SetPetOut(me, null);
            yield return new WaitForSeconds(0.3f);
            Assert.That(GameObject.Find("Pet kangaroo_AI"), Is.Null, "put away, it is gone");
        }

        [UnityTest]
        public IEnumerator EveryFerryHasItsTwoDocksDrawn()
        {
            Assert.That(Object.FindAnyObjectByType<FerryView>(), Is.Not.Null, "every scene with a runner shows ferries (ticket 125)");
            yield return null;
            foreach (var ferry in _runner.World.Ferries)
            {
                Assert.That(GameObject.Find($"Dock {ferry.PortName}_AI"), Is.Not.Null, $"{ferry.Id}: the port dock");
                Assert.That(GameObject.Find($"Dock {ferry.HarbourName}_AI"), Is.Not.Null, $"{ferry.Id}: the harbour dock");
            }
        }

        [UnityTest]
        public IEnumerator TheQuestGiverStandsInTheirVillageOnceTheQuestIsOffered()
        {
            var world = _runner.World;
            var view = Object.FindAnyObjectByType<SideQuestView>();
            Assert.That(view, Is.Not.Null, "every scene with a runner shows side quests (ticket 161)");
            var quest = world.SideQuestList.Single(q => q.Id == "leak-at-the-village");
            Assert.That(world.IsSideQuestOffered(quest.Id), Is.False, "not before the Goblin Warren is cleared");
            yield return null;
            Assert.That(GameObject.Find("Quest giver leak-at-the-village_AI"), Is.Null.Or.Matches<GameObject>(g => !g.activeSelf), "nobody asks yet");

            world.SetClearedGates(new[] { quest.AfterGateId });
            yield return new WaitForSeconds(0.2f);
            var at = world.SideQuestGiverPosition(quest);
            Assert.That(at.HasValue, Is.True, "a village stands near the leak");
            var figure = GameObject.Find("Quest giver leak-at-the-village_AI");
            Assert.That(figure, Is.Not.Null);
            Assert.That(figure.activeSelf, Is.True);
            Assert.That(Vector2.Distance(new Vector2(figure.transform.position.x, figure.transform.position.z), new Vector2(at.Value.X, at.Value.Z)), Is.LessThan(0.1f));
        }
    }
}