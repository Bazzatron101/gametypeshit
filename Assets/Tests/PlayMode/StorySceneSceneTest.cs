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
    /// The first story scene in the real co-op scene (ticket 20): hosting a new world brings the
    /// party to the hub, the arrival scene plays as text, and reading through it ends it. Hosting
    /// that world again does not play it a second time.
    /// </summary>
    public class StorySceneSceneTest
    {

        private static IEnumerator HostInCoop(string saveFolder, int companions = 0)
        {
            GameSaves.Root = saveFolder;
            LogAssert.ignoreFailingMessages = true; // Fish-Net's inactive network managers complain in the editor; see GateSceneTest
            yield return SceneManager.LoadSceneAsync("Coop", LoadSceneMode.Single);
            yield return null;
            LogAssert.ignoreFailingMessages = false;
            var runner = Object.FindAnyObjectByType<SimulationRunner>();
            runner.StartHost(new SimulatedNetwork(0).HostEndpoint, id => JoinPoint.For(runner.World, id, Vec3.Zero), companions);
            yield return new WaitForSeconds(0.2f);
        }

        [UnityTest]
        public IEnumerator TheArrivalScenePlaysOnceForANewWorldAndReadsThrough()
        {
            var folder = TestSaves.UseFreshFolder();
            yield return HostInCoop(folder);
            var player = Object.FindAnyObjectByType<TextScenePlayer>();
            Assert.That(player, Is.Not.Null, "the co-op scene needs the text scene player");
            Assert.That(player.Playing, Is.Not.Null, "the arrival scene is playing");
            Assert.That(player.Playing.Id, Is.EqualTo("arrival"));

            var lines = player.Playing.Lines.Count;
            for (var i = 0; i < lines * 2 + 2 && player.Playing != null; i++)
            {
                player.Advance(); // reveals the rest of the line, then moves on
                yield return null;
            }
            Assert.That(player.Playing, Is.Null, "read to the end");

            // Leave, and host the same world again: the host's world remembers it has played.
            Object.FindAnyObjectByType<SimulationRunner>().StopOnline();
            yield return HostInCoop(folder);
            Assert.That(Object.FindAnyObjectByType<TextScenePlayer>().Playing, Is.Null, "once per world");
        }

        [UnityTest]
        public IEnumerator FriendsSpeakInTheirSceneAndOnlyWhenTheyAreInTheParty()
        {
            // Ticket 52: with the five bots along, the friends' scene plays and every friend line is spoken by a teammate.
            var folder = TestSaves.UseFreshFolder();
            yield return HostInCoop(folder, companions: CompanionParty.Size);
            var player = Object.FindAnyObjectByType<TextScenePlayer>();
            var speakers = new System.Collections.Generic.HashSet<string>();
            for (var i = 0; i < 200 && (player.Playing != null || player.Waiting > 0 || i < 3); i++)
            {
                if (player.Playing != null && player.Playing.Id == "friends-set-out")
                    foreach (var line in player.ReadLines(player.Playing)) speakers.Add(line.speaker);
                player.Advance();
                yield return null;
            }
            var friends = speakers.Where(n => FriendCast.ClassOf(n) != null).ToList();
            Assert.That(friends.Count, Is.EqualTo(CompanionParty.Size), $"all five friends speak; heard {string.Join(", ", speakers)}");
            Assert.That(speakers.Any(n => n != null && n.StartsWith("{friend:")), Is.False, "no seat is left unresolved");
        }

        [UnityTest]
        public IEnumerator ALineForAWorldThatHelpedIsHeardOnlyAfterTheQuestIsDone()
        {
            // Ticket 162: a line that names a side quest is left out until this world has done it; lines with no condition are untouched.
            var folder = TestSaves.UseFreshFolder();
            yield return HostInCoop(folder);
            var player = Object.FindAnyObjectByType<TextScenePlayer>();
            var runner = Object.FindAnyObjectByType<SimulationRunner>();
            var scene = ScriptableObject.CreateInstance<TextSceneAsset>();
            scene.Set("conditional", StoryTrigger.FirstHubArrival, new[]
            {
                new TextSceneAsset.Line { speaker = "A", text = "always" },
                new TextSceneAsset.Line { speaker = "B", text = "helped", ifQuestDone = "leak-at-the-village" },
                new TextSceneAsset.Line { speaker = "C", text = "not helped", ifQuestNotDone = "leak-at-the-village" },
            });
            Assert.That(player.ReadLines(scene).Select(l => l.text), Is.EqualTo(new[] { "always", "not helped" }));

            runner.World.SetSideQuests(new System.Collections.Generic.Dictionary<string, int> { ["leak-at-the-village"] = SimulationWorld.SideQuestDone });
            Assert.That(player.ReadLines(scene).Select(l => l.text), Is.EqualTo(new[] { "always", "helped" }));
            Object.Destroy(scene);
        }
    }
}
