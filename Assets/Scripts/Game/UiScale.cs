using System;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// One scale for every screen and HUD (ticket 154). The screens are laid out at 1920 × 1080; at another height they are drawn bigger or
    /// smaller by the same factor (the screen's height over 1080), times the player's own setting (75% to 200%, saved in PlayerPrefs like
    /// the graphics quality). A screen begins its <c>OnGUI</c> with <c>using var scale = UiScale.Begin();</c> and lays itself out in
    /// <see cref="Width"/> by <see cref="Height"/> instead of <c>Screen.width</c> by <c>Screen.height</c>; IMGUI scales the mouse with it, so
    /// clicks land on what is drawn. A label over something in the world turns the camera's screen point into the scaled space with
    /// <see cref="FromScreen"/>.
    /// </summary>
    public static class UiScale
    {
        /// <summary>The screen height the screens were laid out at.</summary>
        public const float DesignHeight = 1080f;

        public const string PrefsKey = "uiScale";

        /// <summary>The settings the Escape menu steps through, in percent.</summary>
        public static readonly int[] Steps = { 75, 90, 100, 115, 130, 150, 175, 200 };

        /// <summary>Raised when the player's setting changes.</summary>
        public static event Action<int> Changed;

        /// <summary>For tests: the screen size to use instead of the real one (null for the real one).</summary>
        public static Vector2? ScreenOverride { get; set; }

        private static float ScreenWidth => ScreenOverride?.x ?? Screen.width;
        private static float ScreenHeight => ScreenOverride?.y ?? Screen.height;

        /// <summary>The player's setting in percent; 100 until they pick another.</summary>
        public static int SettingPercent
        {
            get
            {
                try { return Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey, 100), Steps[0], Steps[Steps.Length - 1]); }
                catch (Exception) { return 100; }
            }
        }

        /// <summary>Keeps <paramref name="percent"/> (clamped to the steps' range) for this session and the next.</summary>
        public static void SetPercent(int percent)
        {
            percent = Mathf.Clamp(percent, Steps[0], Steps[Steps.Length - 1]);
            try { PlayerPrefs.SetInt(PrefsKey, percent); PlayerPrefs.Save(); }
            catch (Exception) { /* a blocked store: it still takes effect this session */ }
            Changed?.Invoke(percent);
        }

        /// <summary>The next step up, wrapping round to the smallest (what the Escape menu's button does).</summary>
        public static int Next(int percent)
        {
            foreach (var step in Steps)
                if (step > percent) return step;
            return Steps[0];
        }

        /// <summary>How much bigger than designed everything is drawn: the screen's height over 1080, times the setting.</summary>
        public static float Factor => Mathf.Max(0.25f, ScreenHeight / DesignHeight * SettingPercent / 100f);

        /// <summary>The screen's width in the units the screens lay themselves out in.</summary>
        public static float Width => ScreenWidth / Factor;

        /// <summary>The screen's height in the units the screens lay themselves out in.</summary>
        public static float Height => ScreenHeight / Factor;

        /// <summary>A camera's screen point (pixels from the bottom left) as a position in the scaled space (from the top left).</summary>
        public static Vector2 FromScreen(Vector3 screenPoint) => new Vector2(screenPoint.x / Factor, (ScreenHeight - screenPoint.y) / Factor);

        /// <summary>Draws at the UI scale until the returned scope is disposed, which puts the matrix back as it was.</summary>
        public static Scope Begin()
        {
            var previous = GUI.matrix;
            var f = Factor;
            GUI.matrix = Matrix4x4.Scale(new Vector3(f, f, 1f)) * previous;
            return new Scope(previous);
        }

        public readonly struct Scope : IDisposable
        {
            private readonly Matrix4x4 _previous;
            public Scope(Matrix4x4 previous) => _previous = previous;
            public void Dispose() => GUI.matrix = _previous;
        }
    }
}
