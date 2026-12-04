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