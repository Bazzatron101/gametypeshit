using System.Collections;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The Escape menu in the real greybox scene: it is added to the scene when it loads, holds the cursor
    /// while open, and its tester class swap makes the hunter the chosen class where they stand.
    /// </summary>
    public class EscapeMenuSceneTest
    {
        private static readonly PlayerId LocalPlayer = new PlayerId(1);

        private SimulationRunner _runner;

        [UnitySetUp]
        public IEnumerator LoadGreybox()
        {
            TestSaves.UseFreshFolder(classId: "warrior");
            yield return SceneManager.LoadSceneAsync("Greybox", LoadSceneMode.Single);
            _runner = Object.FindAnyObjectByType<SimulationRunner>();
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheMenuIsInTheSceneAndHoldsTheCursor()
        {
            var menu = Object.FindAnyObjectByType<EscapeMenu>();
            Assert.That(menu, Is.Not.Null, "added to the scene on load");
            var camera = Object.FindAnyObjectByType<ThirdPersonCamera>();

            menu.SetOpen(true);
            yield return null;
            Assert.That(menu.IsOpen, Is.True);
            Assert.That(camera.InMenu, Is.True, "the cursor is freed for the menu");

            menu.SetOpen(false);
            yield return null;
            Assert.That(camera.InMenu, Is.False);
        }

        [UnityTest]
        public IEnumerator TheMenuShowsTheCreditsAndGoesBack()
        {
            var menu = Object.FindAnyObjectByType<EscapeMenu>();

            menu.ShowCredits(true);
            yield return null; // drawn for a frame
            Assert.That(menu.IsOpen && menu.IsShowingCredits, Is.True, "Credits opens the menu on the credits (ticket 149)");
            Assert.That(GameCredits.Text, Does.Contain("OpenStreetMap contributors"));

            menu.ShowCredits(false);
            yield return null;
            Assert.That(menu.IsShowingCredits, Is.False);
            Assert.That(menu.IsOpen, Is.True, "Back returns to the menu");

            menu.ShowCredits(true);
            menu.SetOpen(false);
            yield return null;
            menu.SetOpen(true);
            Assert.That(menu.IsShowingCredits, Is.False, "and the menu opens on its buttons again");
            menu.SetOpen(false);
        }

        [UnityTest]
        public IEnumerator TheTesterSwapChangesTheClass()
        {
            var menu = Object.FindAnyObjectByType<EscapeMenu>();
            Assert.That(_runner.World.GetPlayer(LocalPlayer).Class.Id, Is.EqualTo("warrior"));
            Assert.That(menu.CanChangeClass, Is.True, "offline, the player can swap");

            menu.SetOpen(true);
            menu.ChangeClass("wizard");
            yield return null;

            Assert.That(_runner.World.GetPlayer(LocalPlayer).Class.Id, Is.EqualTo("wizard"));
            Assert.That(menu.IsOpen, Is.False, "the menu closes after a swap");
        }
    }
}
