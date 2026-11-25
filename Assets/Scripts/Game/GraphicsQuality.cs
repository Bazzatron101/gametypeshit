using System;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>The graphics quality options (ticket 80).</summary>
    public enum GraphicsLevel
    {
        /// <summary>Also bloom off and a lower render scale.</summary>
        Low,

        /// <summary>SSAO off, shorter and lower-resolution shadows.</summary>
        Medium,

        /// <summary>Everything: SSAO, bloom, long soft shadows, anti-aliasing.</summary>
        High,
    }

    /// <summary>
    /// The player's graphics quality (ticket 80): Low, Medium or High, saved in PlayerPrefs between sessions, High by default (it is a PC game).
    /// Each level is a Unity quality level of the same name with its own render pipeline asset (made by Hunter System > Rendering > Set Up Warm
    /// Look), so changing it takes effect at once with no restart. Bloom follows the level too (the lighting director reads <see cref="BloomOn"/>).
    /// </summary>
    public static class GraphicsQuality
    {
        public const string PrefsKey = "graphicsQuality";

        /// <summary>Raised when the level changes.</summary>
        public static event Action<GraphicsLevel> Changed;

        /// <summary>The saved level; High until the player picks another.</summary>
        public static GraphicsLevel Current
        {
            get
            {
                try { return (GraphicsLevel)Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey, (int)GraphicsLevel.High), 0, 2); }
                catch (Exception) { return GraphicsLevel.High; }
            }
        }

        /// <summary>Whether bloom is drawn at this level (Low turns it off).</summary>
        public static bool BloomOn(GraphicsLevel level) => level != GraphicsLevel.Low;

        /// <summary>Makes <paramref name="level"/> the quality now and keeps it for the next session.</summary>
        public static void Set(GraphicsLevel level)
        {
            try { PlayerPrefs.SetInt(PrefsKey, (int)level); PlayerPrefs.Save(); }
            catch (Exception) { /* a blocked store: it still takes effect this session */ }
            Apply(level);
            Changed?.Invoke(level);
        }

        /// <summary>The next level up, wrapping round (what the Escape menu's button does).</summary>
        public static GraphicsLevel Next(GraphicsLevel level) => (GraphicsLevel)(((int)level + 1) % 3);

        /// <summary>Selects the Unity quality level named like <paramref name="level"/>, if the project has one.</summary>
        public static void Apply(GraphicsLevel level)
        {
            var names = QualitySettings.names;
            var index = Array.IndexOf(names, level.ToString());
            if (index >= 0 && QualitySettings.GetQualityLevel() != index) QualitySettings.SetQualityLevel(index, true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplySavedAtStart() => Apply(Current);
    }
}
