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
    /// The forge in the real co-op scene (ticket 146): Craft on the smith's screen opens the forge, a scripted run of inputs ends with its score in
    /// the craft command, and cancelling before the quench spends nothing. The scoring itself is covered headlessly in ForgeRunTest.
    /// </summary>
    public class ForgeSceneTest
    {
        private SimulationRunner _runner;
        private CraftingPanel _panel;
        private GearRecipeDefinition _recipe;
        private PlayerId _me;

        [UnitySetUp]
        public IEnumerator HostAtTheSmith()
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
            _panel = Object.FindAnyObjectByType<CraftingPanel>();
            _me = _runner.LocalPlayerId.Value;
            var world = _runner.World;
            var smith = world.Smiths.Single();
            _recipe = world.RecipesAt(_me, smith).First(r => world.GearById(r.OutputGearId).Rarity == Rarity.Common);
            foreach (var m in _recipe.Materials) world.GrantMaterial(_me, m.MaterialId, m.Count * 3);
            world.SetGoldForTesting(_me, 100000);
            world.PlacePlayer(_me, smith.Position);
            yield return new WaitForSeconds(0.3f); // the queued gold and materials land on the next ticks
        }

        [UnityTest]
        public IEnumerator CraftOpensTheForgeAndAPerfectScriptedRunSendsItsScoreInTheCraftCommand()
        {
            Assert.That(_panel, Is.Not.Null, "the scene has the smith's screen");
            Assert.That(_panel.InReach, Is.Not.Null);
            _panel.SetOpen(true);
            Assert.That(_panel.Forge, Is.Null);

            _panel.StartForge(_recipe.Id);
            Assert.That(_panel.Forge, Is.Not.Null, "Craft opens the forge");
            Assert.That(_runner.World.GetPlayer(_me).Gold, Is.EqualTo(100000), "nothing is spent yet");

            for (var t = 0; t < 120000 && !_panel.Forge.Finished; t += 10)
            {
                var s = _panel.Forge;
                var held = !s.PopGrade.HasValue && (s.Stage == ForgeStageKind.Heat ? s.GlowPermille < s.Plan.HeatTargetPermille
                    : s.Stage == ForgeStageKind.Strike ? s.SweepPermille >= 500 : s.QuenchPermille >= s.Plan.QuenchTargetPermille);
                _panel.StepForge(10, held);
            }
            Assert.That(_panel.Forge.Finished, Is.True);
            Assert.That(_panel.Forge.Score, Is.EqualTo(100));
            yield return new WaitForSeconds(0.3f);

            var state = _runner.World.GetPlayer(_me);
            Assert.That(state.CraftCount, Is.EqualTo(1), "the craft command arrived with the score");
            Assert.That(state.Bag.Any(g => g.BaseId == _recipe.OutputGearId), Is.True, "a score of 100 is not a ruin");
            Assert.That(state.Gold, Is.EqualTo(100000 - _recipe.Fee));
        }

        [UnityTest]
        public IEnumerator ARunWithNoInputIsRuinedWithAScoreOfZero()
        {
            _panel.SetOpen(true);
            _panel.StartForge(_recipe.Id);
            for (var t = 0; t < 120000 && !_panel.Forge.Finished; t += 10) _panel.StepForge(10, false);
            Assert.That(_panel.Forge.Score, Is.Zero);
            yield return new WaitForSeconds(0.3f);

            var state = _runner.World.GetPlayer(_me);
            Assert.That(state.CraftCount, Is.EqualTo(1), "a ruined craft still counts");
            Assert.That(state.Bag.Any(g => g.BaseId == _recipe.OutputGearId), Is.False, "no piece");
            Assert.That(state.Gold, Is.EqualTo(100000), "the fee stays with the hunter");
        }

        [UnityTest]
        public IEnumerator CancellingBeforeTheQuenchSpendsNothing()
        {
            _panel.SetOpen(true);
            _panel.StartForge(_recipe.Id);
            _panel.StepForge(500, false);

            _panel.CancelForge();
            yield return new WaitForSeconds(0.2f);

            Assert.That(_panel.Forge, Is.Null);
            var state = _runner.World.GetPlayer(_me);
            Assert.That(state.CraftCount, Is.Zero);
            Assert.That(state.Gold, Is.EqualTo(100000));
            Assert.That(state.Materials.Values.Sum(), Is.EqualTo(_recipe.Materials.Sum(m => m.Count * 3)));
        }
    }
}
