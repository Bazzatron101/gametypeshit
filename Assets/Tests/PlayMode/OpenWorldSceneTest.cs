using System.Collections;
using System.IO;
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
    /// The open world to play together (the test build, 2026-11-18): the continent with the co-op scene's parts. A host
    /// starts in the guild town, walks to the Mill cellar's entrance, takes the party into the Goblin Warren and comes back
    /// out where they went in. While inside, the overworld is hidden, so the dungeon is not drawn inside a hill. The
    /// continent's tiles are not in git: without them (Hunter System > Overworld > Rebuild Continent Scene), or without
    /// the scene (Hunter System > Overworld > Rebuild Open World Scene), these tests are skipped.
    /// </summary>
    public class OpenWorldSceneTest
    {
        private SimulationRunner _runner;
        private OverworldScene _overworld;

        [UnitySetUp]
        public IEnumerator HostInTheOpenWorld()
        {
            if (!Directory.Exists(Path.Combine(Application.streamingAssetsPath, "Overworld", "Continent")) || Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "Overworld", "Continent"), "tile_*.bytes").Length == 0) // (the box's corner tiles are deep sea and have no file, ticket 126)
                Assert.Ignore("The continent's tiles are not baked: Hunter System > Overworld > Rebuild Continent Scene.");
            if (SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/OpenWorld.unity") < 0)
                Assert.Ignore("No open world scene: Hunter System > Overworld > Rebuild Open World Scene.");
            TestSaves.UseFreshFolder();
            yield return SceneManager.LoadSceneAsync("OpenWorld", LoadSceneMode.Single);
            yield return null;
            _runner = Object.FindAnyObjectByType<SimulationRunner>();
            _overworld = Object.FindAnyObjectByType<OverworldScene>();
            _runner.Autosave.Enabled = false;
            _runner.StartHost(new SimulatedNetwork(0).HostEndpoint, id => JoinPoint.For(_runner.World, id, Vec3.Zero));
            for (var i = 0; i < 5; i++) yield return null;
        }

        /// <summary>Waits for the simulation to run <paramref name="count"/> ticks: frames without graphics can be far shorter than a tick.</summary>
        private IEnumerator Ticks(int count)
        {
            var until = _runner.World.Tick + count;
            var started = Time.realtimeSinceStartup;
            while (_runner.World.Tick < until && Time.realtimeSinceStartup - started < 10f) yield return null;
            yield return null; // and a frame for the views to catch up
        }

        [UnityTest]
        public IEnumerator ItIsTheContinentWithTheCoopMenuAndNoPlacedPlayer()
        {
            Assert.That(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).Any(m => m.GetType().Name == "CoopLauncher"), Is.True, "host or join from the menu"); // the tests do not reference the Online assembly
            Assert.That(Object.FindAnyObjectByType<BossTelegraphView>(), Is.Not.Null, "a boss's attacks are marked");
            Assert.That(Object.FindAnyObjectByType<GateView>(), Is.Not.Null);
            Assert.That(GameObject.Find("Player 1"), Is.Null, "players are made as they join");
            Assert.That(_runner.World.InOverworld, Is.True);
            Assert.That(Object.FindAnyObjectByType<OnlineViews>().PlayerViewCount, Is.EqualTo(1), "the host's own hunter is drawn");
            yield break;
        }

        [UnityTest]
        public IEnumerator WalkToTheMillCellarGoIntoTheWarrenAndComeBackOut()
        {
            var world = _runner.World;
            var me = _runner.LocalPlayerId.Value;
            var site = world.Overworld.Gates.Single(g => g.GateId == "goblin-warren");

            world.PlacePlayer(me, site.Entrance + new Vec3(1f, 0f, 0f));
            var tile = _overworld.Ground.TileAt(site.Entrance);
            var started = Time.realtimeSinceStartup;
            while (!_overworld.Ground.IsLoaded(tile) && Time.realtimeSinceStartup - started < 30f) yield return null;
            _runner.RequestReady(me, true);
            yield return Ticks(10);

            Assert.That(world.GateEntranceNear(me)?.GateId, Is.EqualTo("goblin-warren"), "at the Mill cellar's entrance");
            Assert.That(world.TryStartGateAtEntrance(me, out var reason), Is.True, reason);
            yield return Ticks(10);

            Assert.That(world.InOverworld, Is.False, "inside the Goblin Warren");
            Assert.That(Object.FindAnyObjectByType<GateView>().IsBuilt, Is.True, "its rooms are drawn");
            Assert.That(_overworld.WorldShown, Is.False, "the overworld is hidden meanwhile");
            Assert.That(_overworld.Shown.activeInHierarchy, Is.False);

            world.LeaveGate();
            yield return Ticks(10);

            Assert.That(world.InOverworld, Is.True, "back out");
            Assert.That(_overworld.WorldShown, Is.True, "and the overworld with it");
            Assert.That(_overworld.Shown.activeInHierarchy, Is.True);
            var at = world.GetPlayer(me).Position;
            Assert.That(new Vec3(at.X - site.Entrance.X, 0f, at.Z - site.Entrance.Z).Length, Is.LessThan(5f), "out at the Mill cellar, not back in town");
        }
    }
}
