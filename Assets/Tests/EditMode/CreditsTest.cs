using System.IO;
using System.Linq;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Ticket 149 (ADR 0028): the map's data is credited in the game, in the words of <c>docs/maps/CREDITS.md</c>. OpenStreetMap's
    /// licence (ODbL) and the Copernicus DEM's terms both ask for their credit wherever the map is used.
    /// </summary>
    public class CreditsTest
    {
        private static string GameText => Resources.Load<TextAsset>(GameCredits.ResourceName)?.text;

        [Test]
        public void TheGameHasACreditsFileWithBothMapCredits()
        {
            Assert.That(GameText, Is.Not.Null.And.Not.Empty, "Assets/Resources/Credits.txt");
            Assert.That(GameText, Does.Contain("OpenStreetMap contributors"));
            Assert.That(GameText, Does.Contain("https://www.openstreetmap.org/copyright"));
            Assert.That(GameText, Does.Contain("Contains modified Copernicus data (2021)."));
            Assert.That(GameText, Does.Contain("fiction about a real place"));
            Assert.That(GameCredits.Text, Is.EqualTo(GameText), "and the menu shows that file");
            Assert.That(GameCredits.MapLine, Does.Contain("OpenStreetMap contributors"));
        }

        /// <summary>Every credit line in docs/maps/CREDITS.md (its bullets, without the bold and code marks, and the fiction line) is in the game, word for word.</summary>
        [Test]
        public void TheGameSaysWhatDocsMapsCreditsSays()
        {
            var path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "docs", "maps", "CREDITS.md"));
            Assume.That(File.Exists(path), path);
            var lines = File.ReadAllLines(path)
                .Where(l => l.StartsWith("- ") || l.Contains("fiction about a real place"))
                .Select(l => (l.StartsWith("- ") ? l.Substring(2) : l).Replace("**", "").Replace("`", "").Trim())
                .ToList();
            Assert.That(lines.Count, Is.GreaterThanOrEqualTo(3), "the elevation, the OpenStreetMap and the fiction lines");
            foreach (var line in lines) Assert.That(GameText, Does.Contain(line));
        }
    }
}
