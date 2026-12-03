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
    /// Ticket 152 in a real scene: the game knows every item's icon from the start, so the gear screen has a picture for the hunter's worn
    /// weapon (IMGUI does not draw in batch mode, so the drawing itself is not seen here).
    /// </summary>
    public class ItemIconSceneTest
    {
        [UnityTest]
        public IEnumerator TheWornWeaponHasItsIcon()
        {
            TestSaves.UseFreshFolder(classId: "warrior");
            yield return SceneManager.LoadSceneAsync("Greybox", LoadSceneMode.Single);
            yield return null;
            var runner = Object.FindAnyObjectByType<SimulationRunner>();
            var weapon = runner.World.GetPlayer(new PlayerId(1)).Worn[(int)GearSlot.Weapon];
            Assert.That(weapon, Is.Not.Null, "a warrior starts with a weapon");
            Assert.That(ItemIcons.For(weapon.Id), Is.Not.Null, $"{weapon.Name} has a picture for the gear screen");
        }
    }
}
