using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The game's credits (ticket 149, ADR 0028): one text file, <c>Assets/Resources/Credits.txt</c>, shown by the Escape menu's
    /// Credits button. Add to that file to credit more (libraries, music); no code changes. Its map lines are
    /// <c>docs/maps/CREDITS.md</c>'s, word for word, which <c>CreditsTest</c> checks.
    /// </summary>
    public static class GameCredits
    {
        /// <summary>The credits file's name under a Resources folder.</summary>
        public const string ResourceName = "Credits";

        /// <summary>The short credit the map screen shows in its corner (OpenStreetMap's licence asks for one wherever the map is shown).</summary>
        public const string MapLine = "© OpenStreetMap contributors";

        private static string _text;

        /// <summary>The credits, read once; a note saying they are missing if the file is.</summary>
        public static string Text
        {
            get
            {
                if (_text != null) return _text;
                var asset = Resources.Load<TextAsset>(ResourceName);
                _text = asset != null ? asset.text : "The credits file (Assets/Resources/Credits.txt) is missing from this build.";
                return _text;
            }
        }
    }
}
