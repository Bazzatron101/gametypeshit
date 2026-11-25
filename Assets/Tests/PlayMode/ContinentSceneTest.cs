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
    /// The whole continent in the real scene (ticket 45): the player starts in the guild town on the
    /// streamed ground, every tile has a far version, and across the map the road reaches Saltreach on
    /// the east coast. The tiles are not in git: rebuild them with Hunter System > Overworld > Rebuild
    /// Continent Scene; without them these tests are skipped.
    /// </summary>
    public class ContinentSceneTest
    {
        private SimulationRunner _runner;

        [UnitySetUp]
        public IEnumerator HostOnTheContinent()
        {
            if (!Directory.Exists(Path.Combine(Application.streamingAssetsPath, "Overworld", "Continent")) || Directory.GetFiles(Path.Combine(Application.streamingAssetsPath, "Overworld", "Continent"), "tile_*.bytes").Length == 0) // (the box's corner tiles are deep sea and have no file, ticket 126)
                Assert.Ignore("The continent's tiles are not baked: Hunter System > Overworld > Rebuild Continent Scene.");
            TestSaves.UseFreshFolder();
            yield return SceneManager.LoadSceneAsync("Continent", LoadSceneMode.Single);
            yield return null;
            _runner = Object.FindAnyObjectByType<SimulationRunner>();
            _runner.Autosave.Enabled = false;
            _runner.StartHost(new SimulatedNetwork(0).HostEndpoint, id => JoinPoint.For(_runner.World, id, Vec3.Zero));
            yield return null;
            yield return null;
        }

        /// <summary>
        /// Waits for the tile under <paramref name="at"/> to stream in, then a few ticks for the player to settle on it.
        /// A jump across the map asks for every tile in the load radius at once, decoded on worker threads and put in
        /// two a frame in no set order, so how long it takes depends on the machine and what else is running
        /// (ticket 93: a fixed one-second wait sometimes ran out first). How fast streaming is, is not what these check.
        /// </summary>
        private IEnumerator TileStreamsIn(OverworldScene scene, Vec3 at)
        {
            var tile = scene.Ground.TileAt(at);
            var started = Time.realtimeSinceStartup;
            while (!scene.Ground.IsLoaded(tile) && Time.realtimeSinceStartup - started < 30f) yield return null;
            Debug.Log($"{tile} streamed in after {Time.realtimeSinceStartup - started:0.00} s (loaded: {scene.Ground.IsLoaded(tile)})");
            var settledAt = _runner.World.Tick + 10;
            while (_runner.World.Tick < settledAt && Time.realtimeSinceStartup - started < 30f) yield return null;
        }

        [UnityTest]
        public IEnumerator ThePlayerStartsInTheGuildTownOnTheContinent()
        {
            var world = _runner.World;
            var scene = Object.FindAnyObjectByType<OverworldScene>();
            Assert.That(world.InOverworld, Is.True);
            Assert.That(scene.Shown.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.name == "Far"), Is.EqualTo(scene.Overworld.TilesX * scene.Overworld.TilesZ), "every tile has a far version (the deep sea's too: the coarse map's shown ground)");

            var me = _runner.LocalPlayerId.Value;
            yield return new WaitForSeconds(0.5f);
            var at = world.GetPlayer(me).Position;
            Assert.That(scene.Ground.IsLoaded(scene.Ground.TileAt(at)), Is.True, "the guild town's tile is loaded");
            Assert.That(world.Ground.KindAt(at), Is.EqualTo(GroundKind.Walkable), $"standing on land in town (at {at.X:0}, {at.Y:0.0}, {at.Z:0})");
            Assert.That(at.X, Is.LessThan(-3500f), "the guild town is on the west island");
        }

        [UnityTest, Ignore("Ticket 126: the roads still follow the drawn map, and this one ends at a spot in the new castle's wall or sea. Ticket 124 re-places the roads on Sicily; delete this Ignore then.")]
        public IEnumerator TheRoadReachesSaltreachOnTheEastCoast()
        {
            var world = _runner.World;
            var scene = Object.FindAnyObjectByType<OverworldScene>();
            var asset = scene.Overworld;
            var main = asset.Roads.OrderByDescending(r => r.points.Max(p => p.x)).First();
            var end = main.points[main.points.Count - 2]; // just before the castle square
            var me = _runner.LocalPlayerId.Value;

            world.PlacePlayer(me, new Vec3(end.x, 0f, end.z));
            yield return TileStreamsIn(scene, world.GetPlayer(me).Position);
            var at = world.GetPlayer(me).Position;
            Assert.That(at.X, Is.GreaterThan(3000f), "far east");
            Assert.That(scene.Ground.IsLoaded(scene.Ground.TileAt(at)), Is.True);
            Assert.That(world.Ground.KindAt(at), Is.EqualTo(GroundKind.Walkable), "the road is walkable ground");
            Assert.That(at.Y, Is.EqualTo(world.Ground.HeightAt(at)).Within(1e-3f), "standing on it");
        }

        [UnityTest]
        public IEnumerator AHunterStandsOnABridgeDeckAboveTheWater()
        {
            var world = _runner.World;
            var scene = Object.FindAnyObjectByType<OverworldScene>();
            var asset = scene.Overworld;
            Assert.That(asset.Bridges.Count, Is.GreaterThanOrEqualTo(4), "the bake made the bridges' decks");
            Assert.That(GameObject.Find("Bridges"), Is.Not.Null, "and the scene draws them");

            var bridge = asset.Bridges.OrderByDescending(b => b.points.Count).First();
            var middle = bridge.points[bridge.points.Count / 2];
            var me = _runner.LocalPlayerId.Value;
            world.PlacePlayer(me, new Vec3(middle.x, 0f, middle.z));
            yield return TileStreamsIn(scene, world.GetPlayer(me).Position);

            var at = world.GetPlayer(me).Position;
            Assert.That(world.Ground.KindAt(at), Is.EqualTo(GroundKind.Walkable), "the deck is walked on");
            Assert.That(at.Y, Is.EqualTo(middle.y).Within(0.05f), "at the deck's height");
            var tile = scene.Ground.TileAt(at);
            Assert.That(scene.Ground.IsLoaded(tile) || scene.Ground.DeepSea.Contains(tile), Is.True, "its tile is loaded, or is deep sea (not baked, ticket 126)");
        }
    }
}