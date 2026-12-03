using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// The town chest's screen (ticket 144): walk up and press E. Two columns, the bag and the chest, with a button to move each piece
    /// across and counts for stacks of materials. Moves go to the simulation as commands, so the host decides.
    /// </summary>
    public sealed class StoragePanel : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private TextScenePlayer _scenes;
        private GUIStyle _title, _label, _button, _heading;
        private Vector2 _bagScroll, _chestScroll;

        public bool IsOpen { get; private set; }

        public StorageDefinition InReach
        {
            get
            {
                var world = _runner != null ? _runner.World : null;
                var me = _runner != null ? _runner.LocalPlayerId : null;
                if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return null;
                return world.StorageInReach(me.Value);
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
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>Asks to move an item in or out of the chest: a <see cref="PlayerAction.Store"/>, Take, StoreAll or TakeAll.</summary>
        public void Move(PlayerAction action)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestAction(me.Value, action);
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

            var area = new Rect(UiScale.Width / 2f - 340, UiScale.Height / 2f - 240, 680, 480);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label((InReach?.Name ?? "Chest").ToUpperInvariant(), _title);
            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUILayout.Width(330));
            GUILayout.Label("Bag", _heading);
            _bagScroll = GUILayout.BeginScrollView(_bagScroll, GUILayout.Height(380));
            foreach (var gear in state.Bag.Where(g => !state.Worn.Contains(g)).OrderBy(g => g.Name))
                Row(gear.Id, gear.Name, null, "Store", () => Move(PlayerAction.Store(gear.Id)), null, ItemIcons.Frame(gear));
            foreach (var pair in state.Materials.OrderBy(m => m.Key))
                Row(pair.Key, world.MaterialById(pair.Key)?.Name ?? pair.Key, pair.Value, "Store", () => Move(PlayerAction.Store(pair.Key)), pair.Value > 1 ? (System.Action)(() => Move(PlayerAction.StoreAll(pair.Key))) : null);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.BeginVertical(GUILayout.Width(330));
            GUILayout.Label("Chest", _heading);
            _chestScroll = GUILayout.BeginScrollView(_chestScroll, GUILayout.Height(380));
            foreach (var gear in state.StoredGear.OrderBy(g => g.Name))
                Row(gear.Id, gear.Name, null, "Take", () => Move(PlayerAction.Take(gear.Id)), null, ItemIcons.Frame(gear));
            foreach (var pair in state.StoredMaterials.OrderBy(m => m.Key))
                Row(pair.Key, world.MaterialById(pair.Key)?.Name ?? pair.Key, pair.Value, "Take", () => Move(PlayerAction.Take(pair.Key)), pair.Value > 1 ? (System.Action)(() => Move(PlayerAction.TakeAll(pair.Key))) : null);
            GUILayout.EndScrollView();
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
            GUILayout.Label("[E] or [Esc] to close", _label);
            GUILayout.EndArea();
        }

        private void Row(string id, string name, int? count, string verb, System.Action one, System.Action all, Color? frame = null)
        {
            GUILayout.BeginHorizontal();
            ItemIcons.Layout(id, 24f, frame); // ticket 152
            GUILayout.Label(count.HasValue ? $"{name}  x{count}" : name, _label, GUILayout.Width(132));
            if (GUILayout.Button(verb, _button, GUILayout.Width(56))) one();
            if (all != null && GUILayout.Button(verb + " all", _button, GUILayout.Width(76))) all();
            GUILayout.EndHorizontal();
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _heading = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }
    }
}
