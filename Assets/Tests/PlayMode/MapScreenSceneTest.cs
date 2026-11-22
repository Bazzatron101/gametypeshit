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
    /// <summary>The map (tickets 136 and 137) in the real overworld scene: it opens, shows the revealed ground, and keeps a waypoint.</summary>
    public class MapScreenSceneTest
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
        public IEnumerator TheMapOpensRevealsWhatTheHunterHasWalkedAndKeepsAWaypoint()
        {
            var world = _runner.World;
            var screen = Object.FindAnyObjectByType<MapScreen>();
            Assert.That(screen, Is.Not.Null, "the overworld scene has a map");
            var me = _runner.LocalPlayerId.Value;
            var at = world.GetPlayer(me).Position;
            yield return new WaitForSeconds(0.3f);
            Assert.That(world.IsRevealed(at.X, at.Z), Is.True, "the ground underfoot is uncovered");
            Assert.That(world.RevealedCellCount, Is.GreaterThan(0));

            screen.SetOpen(true);
            Assert.That(screen.IsOpen, Is.True);
            screen.ToggleWaypoint(new Vector2(at.X + 50f, at.Z + 50f));
            Assert.That(screen.Waypoint.HasValue, Is.True, "a click sets it");
            screen.ToggleWaypoint(screen.Waypoint.Value);
            Assert.That(screen.Waypoint.HasValue, Is.False, "and clicking it again clears it");
            screen.SetOpen(false);
            Assert.That(screen.IsOpen, Is.False);
        }
    }
}
