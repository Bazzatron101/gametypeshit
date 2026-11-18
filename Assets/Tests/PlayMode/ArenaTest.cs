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
    /// Drives the test arena through its panel's actions: spawn chosen enemies, set the level, set
    /// the loadout, and try a skill with a modifier, all in one scene. The underlying world
    /// operations are covered headlessly in SimulationArenaControlsTest.
    /// </summary>
    public class ArenaTest
    {
        private static readonly PlayerId LocalPlayer = new PlayerId(1);

        private SimulationRunner _runner;
        private ArenaPanel _panel;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            TestSaves.UseFreshFolder();
            yield return SceneManager.LoadSceneAsync("Arena", LoadSceneMode.Single);
            _runner = Object.FindAnyObjectByType<SimulationRunner>();
            _panel = Object.FindAnyObjectByType<ArenaPanel>();
            Assert.That(_panel, Is.Not.Null, "Arena scene needs the arena panel");
            Assert.That(_runner.Content, Is.Not.Null, "the arena uses the game's content list");
            _runner.SetCommandSource(LocalPlayer, new ConstantCommandSource(PlayerCommand.None));
            yield return null; // let Start run
        }

        private IEnumerator Until(System.Func<bool> condition, float seconds = 2f)
        {
            var deadline = Time.time + seconds;
            while (!condition() && Time.time < deadline) yield return null;
        }

        private PlayerState Player => _runner.World.GetPlayer(LocalPlayer);

        [UnityTest]
        public IEnumerator EveryWeaponIsInTheBagFromTheStart()
        {
            yield return null;
            var weapons = _runner.Content.Gear.Where(g => g != null && g.Slot == GearSlot.Weapon).Select(g => g.Id).ToList();

            Assert.That(weapons.Count, Is.GreaterThanOrEqualTo(3), "sword, bow and staff");
            Assert.That(Player.Bag.Select(g => g.Id), Is.SupersetOf(weapons));
            Assert.That(Player.Worn[(int)GearSlot.Weapon]?.Id, Is.EqualTo(Player.Class?.StartingWeaponId), "still wearing the class's own weapon");
        }

        [UnityTest]
        public IEnumerator TheSwordReachesAnEnemyAFewMetresAwayAndTheHitShowsItsNumber()
        {
            var goblin = _runner.Content.Enemies.Single(e => e.name == "Goblin");
            var sword = _runner.Content.Gear.Single(g => g.Id == "iron-sword");
            _panel.Wear(sword);
            var p = Player.Position;
            _runner.SpawnEnemy(goblin, new Vector3(p.X, 0f, p.Z + 3f), null); // 3 m ahead: out of the old 2.4 m slash
            yield return null;
            var numbers = _runner.GetComponent<DamageNumbers>();
            Assert.That(numbers, Is.Not.Null, "every runner shows damage numbers");

            _runner.SetCommandSource(LocalPlayer, new ConstantCommandSource(new PlayerCommand(0f, 0f, lightAttack: true)));
            yield return Until(() => numbers.Popups.Count > 0);

            Assert.That(numbers.Popups, Is.Not.Empty, "the slash landed and its number shows");
            Assert.That(numbers.Popups[0].Mine, Is.True, "your own hit, drawn big and yellow");
            Assert.That(numbers.Popups[0].Amount, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator SpawnsAChosenEnemyTypeAndClearsThem()
        {
            var hobgoblin = _runner.Content.Enemies.Single(e => e.name == "Hobgoblin");

            _panel.SpawnRing(hobgoblin, 3);
            yield return null;

            Assert.That(_runner.World.EnemyIds.Count, Is.EqualTo(3));
            Assert.That(_runner.World.EnemyIds.Select(id => _runner.World.GetEnemy(id).Definition.Name), Is.All.EqualTo("Hobgoblin"));
            Assert.That(Object.FindObjectsByType<EnemyView>(FindObjectsSortMode.None).Length, Is.EqualTo(3), "each has a visual");

            _panel.ClearEnemies();
            yield return null;

            Assert.That(_runner.World.EnemyIds, Is.Empty);
            Assert.That(Object.FindObjectsByType<EnemyView>(FindObjectsSortMode.None), Is.Empty);
        }

        [UnityTest]
        public IEnumerator SetsTheLevelThroughTheRealPathIncludingUnlocks()
        {
            _panel.LevelTo(5);
            yield return Until(() => Player.Level == 5);

            Assert.That(Player.Level, Is.EqualTo(5));
            Assert.That(Player.KnownSkills.Select(s => s.Id), Has.Some.EqualTo("shield-bash"), "the Warrior's level 5 unlock happened");
        }

        [UnityTest]
        public IEnumerator SetsTheLoadoutAndTriesASkillWithAModifier()
        {
            _panel.TeachAllSkills();
            yield return Until(() => Player.KnownSkills.Count == _runner.Content.Skills.Count);

            _panel.AssignSlot(5, "fire-bolt");
            yield return Until(() => Player.SkillSlots[5].Skill?.Id == "fire-bolt");
            Assert.That(Player.SkillSlots[5].Skill?.Id, Is.EqualTo("fire-bolt"), "moved to key 6");

            var splitShot = _runner.Content.Modifiers.Single(m => m.Id == "split-shot");
            _panel.ToggleModifier(splitShot);
            yield return Until(() => _panel.IsModifierActive(splitShot));

            _runner.SetCommandSource(LocalPlayer, new ConstantCommandSource(new PlayerCommand(0f, 0f, useSkillSlot: 5)));
            yield return Until(() => _runner.World.Projectiles.Count >= 3);

            Assert.That(_runner.World.Projectiles.Count, Is.EqualTo(3), "Fire Bolt from slot 6, split three ways");
        }

        [UnityTest]
        public IEnumerator AnEliteIsBiggerWithAnAuraAndItsNameOverItsHead()
        {
            var wolfAsset = _runner.Content.Enemies.Single(e => e.name == "DireWolf");
            var grimfang = _runner.Content.Elites.Single(e => e.Id == "grimfang");
            var p = Player.Position;
            var wolf = _runner.SpawnEnemy(wolfAsset, new Vector3(p.X - 6f, 0f, p.Z + 8f), null);
            var elite = _panel.SpawnElite(grimfang);
            Assert.That(elite, Is.Not.Null, "the arena can spawn every elite in the content");
            var plates = _runner.GetComponent<Nameplates>();
            yield return Until(() => elite.ShowsEliteAura && plates.ShownElites.Count > 0);

            Assert.That(elite.ShowsEliteAura, Is.True, "an elite stands in its aura");
            Assert.That(wolf.ShowsEliteAura, Is.False, "an ordinary wolf has none");
            Assert.That(elite.BodyScale.y, Is.EqualTo(wolf.BodyScale.y * 1.4f).Within(1e-3f), "140% of the wolf");
            Assert.That(plates.ShownElites.Select(n => n.name), Is.EqualTo(new[] { "Grimfang, Pack Leader" }), "only the elite has a nameplate");

            _runner.World.DespawnEnemy(elite.Id);
            yield return Until(() => plates.ShownElites.Count == 0);
            Assert.That(plates.ShownElites, Is.Empty);
        }
    }
}
