using System.Linq;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEditor;

namespace HunterSystem.Tests
{
    /// <summary>Ticket 152: the screens find an item's icon by the id the world uses for it.</summary>
    public class ItemIconsTest
    {
        private static GameContentAsset Content() => AssetDatabase.FindAssets("t:GameContentAsset")
            .Select(g => AssetDatabase.LoadAssetAtPath<GameContentAsset>(AssetDatabase.GUIDToAssetPath(g))).Single();

        [Test]
        public void ARarityCopyOfGearAndACookedMealFindTheirItemsIcon()
        {
            var content = Content();
            ItemIcons.Use(content);
            var gear = content.Gear.First(g => g != null && g.Icon != null);
            var recipe = content.MealRecipes.First(r => r != null && r.Icon != null);
            var scroll = content.Scrolls.First(s => s != null && s.Icon != null);

            Assert.That(ItemIcons.For(gear.Id), Is.SameAs(gear.Icon));
            Assert.That(ItemIcons.For(gear.Id + "#Epic"), Is.SameAs(gear.Icon), "a rarity copy shows its piece's picture");
            Assert.That(ItemIcons.For(recipe.Id + "@10"), Is.SameAs(recipe.Icon), "a cooked meal shows its recipe's picture");
            Assert.That(ItemIcons.For(scroll.Id), Is.SameAs(scroll.Icon));
            Assert.That(ItemIcons.For("no-such-item"), Is.Null);
            Assert.That(ItemIcons.For(null), Is.Null);
        }
    }
}
