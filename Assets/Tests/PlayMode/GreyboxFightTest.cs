using System.Collections;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Checks the first fight in the real greybox scene: the Goblin closes in, the player's
    /// light attacks land, and the defeated Goblin disappears. Damage rules are covered headlessly.
    /// </summary>
    public class GreyboxFightTest
    {
        private static readonly PlayerId LocalPlayer = new PlayerId(1);

        [UnityTest]
        public IEnumerator GoblinChasesInAndIsDefeatedByLightAttacks()
        {
            TestSaves.UseFreshFolder();
            yield return SceneManager.LoadSceneAsync("Greybox", LoadSceneMode.Single);
            var runner = Object.FindAnyObjectByType<SimulationRunner>();
            var player = runner.World.GetPlayer(LocalPlayer).Position;
            var here = new Vector3(player.X, player.Y, player.Z);

            // The scene has three goblins (ticket 06 added two at 10.8 m); this is the one straight ahead, 8 m out.
            // FindAnyObjectByType picks any of them, in no set order (ticket 93).
            var goblin = Object.FindObjectsByType<EnemyView>(FindObjectsSortMode.None)
                .OrderBy(v => Vector3.Distance(v.transform.position, here)).FirstOrDefault();
            Assert.That(goblin, Is.Not.Null, "Greybox scene needs a Goblin EnemyView");
            var start = goblin.transform.position;
            Assert.That(Vector3.Distance(start, here), Is.EqualTo(8f).Within(0.01f), "the nearest goblin starts 8 m out");

            // Holding attack: the cooldown, not the input, sets the pace.
            runner.SetCommandSource(LocalPlayer, new ConstantCommandSource(new PlayerCommand(0f, 0f, lightAttack: true)));

            var reach = 0f;
            var deadline = Time.time + 10f;
            while (!goblin.ShowsDefeated && Time.time < deadline)
            {
                foreach (var e in runner.FrameEvents)
                    if (e is AttackPerformed swing && swing.Player == LocalPlayer) reach = Mathf.Max(reach, swing.Range); // the class weapon's reach
                yield return null;
            }

            Assert.That(goblin.ShowsDefeated, Is.True, "Goblin body hidden after defeat");
            Assert.That(runner.World.GetEnemy(goblin.Id).IsDefeated, Is.True);
            // It chased in: it started out of the swing's reach, and the player stood still, so it walked into it.
            Assert.That(reach, Is.GreaterThan(0f).And.LessThan(Vector3.Distance(start, here) - 4f), "the player swung a weapon whose reach ends well short of the goblin's start");
            var now = runner.World.GetPlayer(LocalPlayer).Position;
            Assert.That(Vector3.Distance(goblin.transform.position, new Vector3(now.X, now.Y, now.Z)), Is.LessThanOrEqualTo(reach), "it chased in from 8 m to within the swing's reach");
        }
    }
}
