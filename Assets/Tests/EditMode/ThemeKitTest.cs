using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>Dungeon theme kits (ticket 77): a gate names a kit by one field, and the kit holds the look.</summary>
    public class ThemeKitTest
    {
        private static GameContentAsset Content() =>
            AssetDatabase.FindAssets("t:GameContentAsset").Select(g => AssetDatabase.LoadAssetAtPath<GameContentAsset>(AssetDatabase.GUIDToAssetPath(g))).Single();

        [Test]
        public void TheContentHasTheGoblinWarrenAndBeastCaveKitsAndTheyLookDifferent()
        {
            var content = Content();
            var warren = content.ThemeKitById("goblin-warren");
            var cave = content.ThemeKitById("beast-cave");

            Assert.That(warren, Is.Not.Null);
            Assert.That(cave, Is.Not.Null);
            Assert.That(warren.Floor, Is.Not.EqualTo(cave.Floor));
            Assert.That(warren.Wall, Is.Not.EqualTo(cave.Wall));
            Assert.That(warren.Doorway, Is.Not.EqualTo(cave.Doorway));
            Assert.That(warren.Props.Select(p => p.kind), Does.Contain(KitProp.Torch), "a warren has torches");
            Assert.That(cave.Props.Select(p => p.kind), Does.Contain(KitProp.Stalagmite), "a cave has stalagmites");
            Assert.That(cave.Props.Any(p => p.kind == KitProp.Torch), Is.False, "the cave has none");
            Assert.That(content.ThemeKitById(null), Is.Null);
            Assert.That(content.ThemeKitById("nowhere"), Is.Null);
        }

        [Test]
        public void EachGateNamesItsKitAndChangingItIsOneField()
        {
            var content = Content();
            string KitOf(string gateId) => content.Gates.Single(g => g.Id == gateId).ToDefinition(new Dictionary<ScriptableObject, EnemyDefinition>()).ThemeId;

            Assert.That(KitOf("goblin-warren"), Is.EqualTo("goblin-warren"));
            Assert.That(KitOf("thornwood-hollow"), Is.EqualTo("beast-cave"));
            Assert.That(KitOf("battlefield"), Is.EqualTo("goblin-warren"));
            Assert.That(content.Gates.Where(g => g.ThemeKit != null).All(g => content.ThemeKitById(g.ThemeKit.Id) == g.ThemeKit), Is.True, "every kit a gate names is in the content");

            var gate = content.Gates.Single(g => g.Id == "goblin-warren");
            var original = gate.ThemeKit;
            try
            {
                gate.SetThemeKit(content.ThemeKitById("beast-cave")); // the one field
                Assert.That(gate.ToDefinition(new Dictionary<ScriptableObject, EnemyDefinition>()).ThemeId, Is.EqualTo("beast-cave"));
                gate.SetThemeKit(null);
                Assert.That(gate.ToDefinition(new Dictionary<ScriptableObject, EnemyDefinition>()).ThemeId, Is.Null, "none is the plain look");
            }
            finally { gate.SetThemeKit(original); }
        }

        [Test]
        public void TheKitIdIsKeptOnTheFloorViewsOfAGate()
        {
            var gate = new GateDefinition { Id = "g", Name = "G", ThemeId = "beast-cave" };
            gate.Rooms.Add(new RoomDefinition());
            var lower = new GateDefinition();
            lower.Rooms.Add(new RoomDefinition());
            gate.Floors.Add(lower);

            Assert.That(gate.FloorAt(1).ThemeId, Is.EqualTo("beast-cave"), "a lower floor wears the gate's kit");
        }

        [Test]
        public void EveryKitHasAnIdAndNoTwoShareOne()
        {
            var kits = Content().ThemeKits.Where(k => k != null).ToList();

            Assert.That(kits.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(kits.All(k => !string.IsNullOrWhiteSpace(k.Id)), Is.True);
            Assert.That(kits.Select(k => k.Id).Distinct().Count(), Is.EqualTo(kits.Count));
        }
    }
}
