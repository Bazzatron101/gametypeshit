using System.Collections.Generic;
using System.Linq;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// Plays text-only story scenes (ticket 20) when the simulation starts one: a panel across the
    /// bottom of the screen with the speaker's name and the line, revealed letter by letter. Space,
    /// Enter or a click finishes the line or moves on; Esc skips the rest. Each player reads at their
    /// own pace; the game carries on underneath (scenes play in the safe hub).
    /// </summary>
    public sealed class TextScenePlayer : MonoBehaviour
    {
        [SerializeField, Min(5f), Tooltip("How fast a line is revealed, in characters per second")] private float charactersPerSecond = 45f;

        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private TextSceneAsset _scene;
        private readonly System.Collections.Generic.Queue<TextSceneAsset> _waiting = new System.Collections.Generic.Queue<TextSceneAsset>();
        private int _line;
        private float _shownSince;
        private readonly List<TextSceneAsset.Line> _lines = new List<TextSceneAsset.Line>(); // the scene's lines for this party (ticket 52)
        private GUIStyle _speaker, _text, _hint;

        /// <summary>The scene being read, or null.</summary>
        public TextSceneAsset Playing => _scene;

        /// <summary>Scenes waiting their turn (two can start on the same tick).</summary>
        public int Waiting => _waiting.Count;

        /// <summary>Which line of it is on screen.</summary>
        public int LineIndex => _line;

        /// <summary>True while the current line is still being revealed.</summary>
        public bool Revealing => _scene != null && Revealed(CurrentText) < CurrentText.Length;

        private string CurrentText => _scene != null && _line < _lines.Count ? _lines[_line].text ?? "" : "";

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
            if (FindAnyObjectByType<FriendBarks>() == null) gameObject.AddComponent<FriendBarks>(); // friends speak up in runs (ticket 52)
        }

        private void LateUpdate()
        {
            if (_runner == null || _runner.Content == null) return;
            foreach (var e in _runner.FrameEvents)
            {
                if (!(e is StorySceneStarted started)) continue;
                foreach (var scene in _runner.Content.Scenes)
                    if (scene != null && scene.Id == started.SceneId) Play(scene);
            }
        }

        private void Update()
        {
            if (_scene == null) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) Skip();
            else if ((keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) ||
                     (mouse != null && mouse.leftButton.wasPressedThisFrame)) Advance();
        }

        /// <summary>Plays <paramref name="scene"/> now, or after the one being read.</summary>
        public void Play(TextSceneAsset scene)
        {
            if (scene == null || scene.Lines.Count == 0) return;
            if (!ReadLines(scene).Any() || !FriendsHaveTheirSay(scene)) return; // a scene of the friends' talk, with none of them here
            if (_scene != null)
            {
                _waiting.Enqueue(scene);
                return;
            }
            if (_camera != null) _camera.ReleaseCursorForMenu(this);
            var board = FindAnyObjectByType<GateBoard>();
            if (board != null) board.SetOpen(false); // one panel at a time
            Begin(scene);
        }

        private void Begin(TextSceneAsset scene)
        {
            _scene = scene;
            _lines.Clear();
            _lines.AddRange(ReadLines(scene));
            _line = 0;
            _shownSince = Time.unscaledTime;
        }

        /// <summary>
        /// The scene's lines as this party hears them (ticket 52): a line spoken from a friend's seat is spoken by the friend of that
        /// class who is in the party, and left out when there is none, so a scene reads well with any of them missing.
        /// </summary>
        public IEnumerable<TextSceneAsset.Line> ReadLines(TextSceneAsset scene)
        {
            var here = PartyNames();
            var world = _runner != null ? _runner.World : null;
            foreach (var line in scene.Lines)
            {
                if (!string.IsNullOrEmpty(line.ifQuestDone) && (world == null || world.SideQuestStateOf(line.ifQuestDone) != SimulationWorld.SideQuestDone)) continue; // a line for a world that helped (ticket 162)
                if (!string.IsNullOrEmpty(line.ifQuestNotDone) && world != null && world.SideQuestStateOf(line.ifQuestNotDone) == SimulationWorld.SideQuestDone) continue;
                var speaker = FriendCast.Resolve(line.speaker, here, out var leaveOut);
                if (leaveOut) continue;
                yield return new TextSceneAsset.Line { speaker = speaker, text = line.text };
            }
        }

        /// <summary>False for a scene that gives friends their seats when none of them is in the party: with no one to talk to, its narration and the hunter's replies would stand alone.</summary>
        private bool FriendsHaveTheirSay(TextSceneAsset scene)
        {
            var here = PartyNames();
            var any = false;
            foreach (var line in scene.Lines)
            {
                if (!FriendCast.IsSeat(line.speaker, out _)) continue;
                any = true;
                FriendCast.Resolve(line.speaker, here, out var leaveOut);
                if (!leaveOut) return true;
            }
            return !any;
        }

        private List<string> PartyNames()
        {
            var names = new List<string>();
            var world = _runner != null ? _runner.World : null;
            if (world == null) return names;
            foreach (var id in world.PlayerIds) names.Add(world.GetPlayer(id).Name);
            return names;
        }

        /// <summary>Finishes revealing the line, or moves to the next; after the last, the scene ends.</summary>
        public void Advance()
        {
            if (_scene == null) return;
            if (Revealing)
            {
                _shownSince = float.NegativeInfinity; // show it all
                return;
            }
            _line++;
            _shownSince = Time.unscaledTime;
            if (_line >= _lines.Count) End(recapture: true);
        }

        /// <summary>Skips the rest of this scene (Esc). The cursor is left free, as Esc leaves it everywhere else.</summary>
        public void Skip() => End(recapture: false);

        private void End(bool recapture)
        {
            if (_scene == null) return;
            if (_waiting.Count > 0)
            {
                Begin(_waiting.Dequeue()); // the next one, still in the same menu
                return;
            }
            _scene = null;
            if (_camera != null) _camera.EndMenu(this, recapture);
        }

        private int Revealed(string text) =>
            float.IsNegativeInfinity(_shownSince) ? text.Length : Mathf.Min(text.Length, (int)((Time.unscaledTime - _shownSince) * charactersPerSecond));

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (_scene == null) return;
            EnsureStyles();
            var line = _lines[_line];
            var width = Mathf.Min(900f, UiScale.Width - 40f);
            var area = new Rect((UiScale.Width - width) / 2f, UiScale.Height - 220, width, 190);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none); // twice: a darker panel with the default skin
            var inner = new Rect(area.x + 18, area.y + 12, area.width - 36, area.height - 24);
            if (!string.IsNullOrEmpty(line.speaker)) GUI.Label(new Rect(inner.x, inner.y, inner.width, 24), line.speaker, _speaker);
            var text = CurrentText;
            GUI.Label(new Rect(inner.x, inner.y + 30, inner.width, inner.height - 56), text.Substring(0, Revealed(text)), _text);
            GUI.Label(new Rect(inner.x, inner.yMax - 22, inner.width, 22),
                $"{_line + 1}/{_lines.Count}    [Space] continue    [Esc] skip", _hint);
        }

        private void EnsureStyles()
        {
            if (_speaker != null) return;
            _speaker = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold };
            _text = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
            _hint = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.LowerRight };
        }
    }
}
