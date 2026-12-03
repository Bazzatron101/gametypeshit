using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HunterSystem.Game
{
    /// <summary>
    /// The Escape menu: Resume, a tester's class swap, the camera, graphics and UI scale (ticket 154), the credits (ticket 149), and Exit game. Escape opens it when no other menu or
    /// story scene has the screen (those close on Escape first), and Escape or Resume closes it. The class
    /// swap uses the arena's <see cref="SimulationWorld.ChangeClassForTesting"/>, so it works offline and for
    /// the host; a guest's world belongs to the host, so a guest is told to swap in a solo game. The swap is
    /// saved like any progress. Exiting asks once, then saves and quits (the runner saves on quit).
    /// Added to every scene with a <see cref="SimulationRunner"/> when it loads, so built scenes need no rebuild.
    /// </summary>
    [DefaultExecutionOrder(-50)] // before the panels, which close on the same Escape press
    public sealed class EscapeMenu : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private TextScenePlayer _scenes;
        private GUIStyle _title, _text, _button, _current, _note;
        private bool _confirmExit;
        private bool _showClasses;
        private bool _showCredits;
        private Vector2 _creditsScroll;
        private Vector2 _menuScroll;

        /// <summary>True while the menu is open (for tests).</summary>
        public bool IsOpen { get; private set; }

        /// <summary>True while the menu shows the credits in place of its buttons (ticket 149).</summary>
        public bool IsShowingCredits => IsOpen && _showCredits;

        /// <summary>Shows the credits (opening the menu if needed), or goes back to the menu's buttons.</summary>
        public void ShowCredits(bool show)
        {
            if (show) SetOpen(true);
            _showCredits = show && IsOpen;
            _creditsScroll = Vector2.zero;
        }

        /// <summary>True when this machine may swap its hunter's class: offline, or as the host.</summary>
        public bool CanChangeClass =>
            _runner != null && _runner.World != null && _runner.LocalPlayerId is { } me && _runner.World.HasPlayer(me)
            && (!_runner.IsOnline || _runner.Host != null) && _runner.Classes.Count > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AddToScenes()
        {
            AddTo(SceneManager.GetActiveScene());
            SceneManager.sceneLoaded += (scene, _) => AddTo(scene);
        }

        private static void AddTo(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var runner = root.GetComponentInChildren<SimulationRunner>();
                if (runner == null) continue;
                if (runner.GetComponent<EscapeMenu>() == null) runner.gameObject.AddComponent<EscapeMenu>();
                return;
            }
        }

        private void Start()
        {
            _runner = GetComponent<SimulationRunner>();
            if (_runner == null) _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (IsShowingCredits) { ShowCredits(false); return; } // Escape steps back from the credits to the menu
            if (IsOpen) { SetOpen(false); return; }
            if (_scenes == null) _scenes = FindAnyObjectByType<TextScenePlayer>();
            if (_scenes != null && _scenes.Playing != null) return; // Escape skips the story scene
            if (_camera != null && _camera.InMenu) return;          // another menu closes on this press
            SetOpen(true);
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            _confirmExit = false;
            _showClasses = false;
            _showCredits = false;
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>Makes the local hunter a <paramref name="classId"/> where they stand (offline or host only).</summary>
        public void ChangeClass(string classId)
        {
            if (!CanChangeClass) return;
            _runner.World.ChangeClassForTesting(_runner.LocalPlayerId.Value, classId);
            SetOpen(false);
        }

        /// <summary>Saves and quits; in the editor it stops play mode instead.</summary>
        public void ExitGame()
        {
            if (_runner != null) _runner.SaveBeforeExit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (!IsOpen) return;
            EnsureStyles();
            if (_showCredits) { DrawCredits(); return; }
            var classes = _runner != null ? _runner.Classes : null;
            var rows = _showClasses && classes != null ? classes.Count : 0;
            var width = Mathf.Min(420f, UiScale.Width - 40f);
            var height = Mathf.Min(428f + rows * 40f, UiScale.Height - 40f); // taller than the screen (a large UI scale): it scrolls (ticket 154)
            var area = new Rect((UiScale.Width - width) / 2f, Mathf.Max(20f, (UiScale.Height - height) / 2f), width, height);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none); // twice: a darker panel with the default skin
            GUILayout.BeginArea(new Rect(area.x + 18, area.y + 12, area.width - 36, area.height - 24));
            _menuScroll = GUILayout.BeginScrollView(_menuScroll);
            GUILayout.Label("Paused", _title);
            GUILayout.Space(6);

            if (GUILayout.Button("Resume", _button, GUILayout.Height(40))) SetOpen(false);

            if (GUILayout.Button(_showClasses ? "Change class (tester) ▲" : "Change class (tester) ▼", _button, GUILayout.Height(40)))
                _showClasses = !_showClasses;
            if (_showClasses) DrawClasses(classes);

            if (_camera != null && GUILayout.Button(_camera.IsFirstPerson ? "Camera: first person (click for third)" : "Camera: third person (click for first)", _button, GUILayout.Height(40)))
                _camera.SetFirstPerson(!_camera.IsFirstPerson); // ticket 138; V does the same in play
            var quality = GraphicsQuality.Current; // ticket 80: Low, Medium or High, kept between sessions, at once
            if (GUILayout.Button($"Graphics: {quality} (click for {GraphicsQuality.Next(quality)})", _button, GUILayout.Height(40))) GraphicsQuality.Set(GraphicsQuality.Next(quality));
            var scale = UiScale.SettingPercent; // ticket 154: the size of every screen and HUD, kept between sessions
            if (GUILayout.Button($"Text and menus: {scale}% (click for {UiScale.Next(scale)}%)", _button, GUILayout.Height(40))) UiScale.SetPercent(UiScale.Next(scale));
            if (GUILayout.Button("Credits", _button, GUILayout.Height(40))) ShowCredits(true);
            GUILayout.Space(6);
            if (!_confirmExit)
            {
                if (GUILayout.Button("Exit game", _button, GUILayout.Height(40))) _confirmExit = true;
            }
            else
            {
                GUILayout.Label("Exit the game? Your hunter is saved first.", _text);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Exit", _button, GUILayout.Height(36))) ExitGame();
                if (GUILayout.Button("Cancel", _button, GUILayout.Height(36))) _confirmExit = false;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>The credits, scrolling, with a Back button (Escape goes back too).</summary>
        private void DrawCredits()
        {
            var width = Mathf.Min(640f, UiScale.Width - 40f);
            var height = Mathf.Min(520f, UiScale.Height - 40f);
            var area = new Rect((UiScale.Width - width) / 2f, (UiScale.Height - height) / 2f, width, height);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 18, area.y + 12, area.width - 36, area.height - 24));
            GUILayout.Label("Credits", _title);
            GUILayout.Space(6);
            _creditsScroll = GUILayout.BeginScrollView(_creditsScroll);
            GUILayout.Label(GameCredits.Text, _text);
            GUILayout.EndScrollView();
            GUILayout.Space(6);
            if (GUILayout.Button("Back", _button, GUILayout.Height(36))) ShowCredits(false);
            GUILayout.EndArea();
        }

        private void DrawClasses(System.Collections.Generic.IReadOnlyList<ClassDefinition> classes)
        {
            if (!CanChangeClass)
            {
                GUILayout.Label(_runner != null && _runner.Client != null
                    ? "In someone else's world, only the host can change classes. Swap in a solo game, then join."
                    : "No hunter to change yet.", _note);
                return;
            }
            var current = _runner.World.GetPlayer(_runner.LocalPlayerId.Value).Class?.Id;
            GUILayout.Label("Swaps your hunter's class where you stand. Specialties are cleared; the new class's weapon is given. Saved like any progress.", _note);
            foreach (var c in classes)
            {
                var isCurrent = c.Id == current;
                if (GUILayout.Button(isCurrent ? c.Name + " (current)" : c.Name, isCurrent ? _current : _button, GUILayout.Height(34)) && !isCurrent)
                    ChangeClass(c.Id);
            }
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _text = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _note = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 16 };
            _current = new GUIStyle(_button) { fontStyle = FontStyle.Bold };
            _current.normal.textColor = _current.hover.textColor = new Color(0.55f, 0.85f, 1f);
        }
    }
}
