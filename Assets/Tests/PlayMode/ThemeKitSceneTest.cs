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
    /// <summary>The theme kit in the real co-op scene (ticket 77): the same room piece is dressed differently under different kits.</summary>
    public class ThemeKitSceneTest
    {
        private SimulationRunner _runner;

        [UnitySetUp]
        public IEnumerator HostInTheHub()
        {
            var root = TestSaves.UseFreshFolder();
            new CharacterSaves(root).Save(new CharacterRecord { ClassId = "warrior", Name = "Tester", SpeciesId = "kangaroo" });
            LogAssert.ignoreFailingMessages = true; // Fish-Net's inactive network managers complain in the editor; see GateSceneTest
            yield return SceneManager.LoadSceneAsync("Coop", LoadSceneMode.Single);
            yield return null;
            LogAssert.ignoreFailingMessages = false;
            _runner = Object.FindAnyObjectByType<SimulationRunner>();
            _runner.Autosave.Enabled = false;
            _runner.StartHost(new SimulatedNetwork(0).HostEndpoint, id => JoinPoint.For(_runner.World, id, Vec3.Zero));
            yield return null;
            yield return null;
        }

        private IEnumerator Enter(string gateId)
        {
            if (_runner.World.HasGate) _runner.World.LeaveGate();
            yield return new WaitForSeconds(0.2f);
            _runner.World.StartGate(gateId);
            yield return new WaitForSeconds(0.4f);
        }

        private static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

        private static Color FloorColour()
        {
            var floor = GameObject.Find("Room 0 floor");
            Assert.That(floor, Is.Not.Null, "the gate is drawn");
            return floor.GetComponent<Renderer>().sharedMaterial.color;
        }

        [UnityTest]
        public IEnumerator TheGoblinWarrenAndTheBeastCaveAreDrawnInTheirOwnColoursWithTheirOwnProps()
        {
            var content = _runner.Content;
            yield return Enter("goblin-warren");
            var view = Object.FindAnyObjectByType<GateView>();
            Assert.That(view.Kit?.Id, Is.EqualTo("goblin-warren"));
            Assert.That(Same(FloorColour(), content.ThemeKitById("goblin-warren").Floor), Is.True);
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name.Contains("Torch") && t.name.EndsWith("flame_AI") == false && t.name.Contains("post")), Is.True, "torches along the walls");

            yield return Enter("thornwood-hollow");
            Assert.That(view.Kit?.Id, Is.EqualTo("beast-cave"));
            Assert.That(Same(FloorColour(), content.ThemeKitById("beast-cave").Floor), Is.True, "another kit, another floor");
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name.Contains("Stalagmite")), Is.True, "stalagmites in the cave");
            Assert.That(Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name.Contains("Torch")), Is.False, "and no torches left from the last gate");
        }
    }
}
