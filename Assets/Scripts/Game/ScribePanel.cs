using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// The scribe's screen (ticket 132): walk up and press E. Pick two scrolls from the bag and a material, then Fuse. A listed pair with
    /// its catalyst makes a new scroll and is remembered; any other try loses the material and keeps the scrolls. Found fusions are listed.
    /// Fusing is a command, so the host decides.
    /// </summary>
    public sealed class ScribePanel : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private TextScenePlayer _scenes;
        private GUIStyle _title, _label, _button, _heading, _selected;
        private Vector2 _scrollsScroll, _materialsScroll, _foundScroll;
        private readonly List<int> _pickedScrolls = new List<int>(); // indexes into the bag's scroll list, at most two
        private string _catalyst;
        private string _message = "";

        public bool IsOpen { get; private set; }

        public ScribeDefinition InReach
        {
            get
            {
                var world = _runner != null ? _runner.World : null;
                var me = _runner != null ? _runner.LocalPlayerId : null;
                if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return null;
                return world.ScribeInReach(me.Value);
            }
        }

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private void Update()
        {
            if (IsOpen && InReach == null) SetOpen(false);
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (_scenes == null) _scenes = FindAnyObjectByType<TextScenePlayer>();
            if (_scenes != null && _scenes.Playing != null) return;
            if (keyboard.eKey.wasPressedThisFrame && (IsOpen || InReach != null)) SetOpen(!IsOpen);
            else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame) SetOpen(false);
            if (_runner != null && _runner.World != null && _runner.LocalPlayerId.HasValue) ReadResult();
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>Asks the scribe to fuse these two scrolls with this material.</summary>
        public void Fuse(string scrollA, string scrollB, string catalyst)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestAction(me.Value, PlayerAction.Fuse(scrollA, scrollB, catalyst));
        }

        private void ReadResult()
        {
            foreach (var e in _runner.FrameEvents.OfType<FusionAttempted>())
            {
                if (e.Player != _runner.LocalPlayerId) continue;
                var name = e.ResultScrollId != null ? _runner.World.ScrollById(e.ResultScrollId)?.Name : null;
                _message = e.Success ? $"The ink runs together: you hold {name}." : "Nothing happens. The material is gone; the scrolls are as they were.";
                _pickedScrolls.Clear();
            }
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (!IsOpen) return;
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            var state = world.GetPlayer(me.Value);
            EnsureStyles();
            _pickedScrolls.RemoveAll(i => i >= state.Scrolls.Count);
            if (_catalyst != null && !state.Materials.ContainsKey(_catalyst)) _catalyst = null;

            var area = new Rect(UiScale.Width / 2f - 400, UiScale.Height / 2f - 250, 800, 500);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label((InReach?.Name ?? "Scribe").ToUpperInvariant(), _title);
            GUILayout.Label("Pick two scrolls and a material. Only some pairs fuse: try and see.", _label);
            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUILayout.Width(250));
            GUILayout.Label("Scrolls", _heading);
            _scrollsScroll = GUILayout.BeginScrollView(_scrollsScroll, GUILayout.Height(300));
            if (state.Scrolls.Count == 0) GUILayout.Label("You hold no scrolls.", _label);
            for (var i = 0; i < state.Scrolls.Count; i++)
            {
                var picked = _pickedScrolls.Contains(i);
                GUILayout.BeginHorizontal();
                ItemIcons.Layout(state.Scrolls[i].Id, 26f); // ticket 152
                if (GUILayout.Button(state.Scrolls[i].Name, picked ? _selected : _button))
                {
                    if (picked) _pickedScrolls.Remove(i);
                    else { if (_pickedScrolls.Count >= 2) _pickedScrolls.RemoveAt(0); _pickedScrolls.Add(i); }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(GUILayout.Width(230));
            GUILayout.Label("Material", _heading);
            _materialsScroll = GUILayout.BeginScrollView(_materialsScroll, GUILayout.Height(300));
            if (state.Materials.Count == 0) GUILayout.Label("You hold no materials.", _label);
            foreach (var pair in state.Materials.OrderBy(m => m.Key))
            {
                GUILayout.BeginHorizontal();
                ItemIcons.Layout(pair.Key, 26f);
                if (GUILayout.Button($"{world.MaterialById(pair.Key)?.Name ?? pair.Key}  x{pair.Value}", _catalyst == pair.Key ? _selected : _button)) _catalyst = _catalyst == pair.Key ? null : pair.Key;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.BeginVertical();
            GUILayout.Label("Fusions you have found", _heading);
            _foundScroll = GUILayout.BeginScrollView(_foundScroll, GUILayout.Height(300));
            if (state.FoundFusions.Count == 0) GUILayout.Label("None yet.", _label);
            foreach (var id in state.FoundFusions)
            {
                var fusion = world.FusionById(id);
                if (fusion == null) continue;
                GUILayout.Label($"{world.ScrollById(fusion.ScrollAId)?.Name} + {world.ScrollById(fusion.ScrollBId)?.Name} + {world.MaterialById(fusion.CatalystId)?.Name}\n   = {world.ScrollById(fusion.ResultScrollId)?.Name}", _label);
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
            var ready = _pickedScrolls.Count == 2 && _catalyst != null;
            GUI.enabled = ready;
            if (GUILayout.Button("Fuse", _button, GUILayout.Height(36)) && ready)
                Fuse(state.Scrolls[_pickedScrolls[0]].Id, state.Scrolls[_pickedScrolls[1]].Id, _catalyst);
            GUI.enabled = true;
            GUILayout.Label(_message, _label);
            GUILayout.Label("[E] or [Esc] to close", _label);
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _heading = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
            _selected = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold };
            _selected.normal.textColor = new Color(0.4f, 0.85f, 1f);
        }
    }
}
