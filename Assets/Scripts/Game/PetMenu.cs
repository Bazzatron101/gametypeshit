using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The pet screen (ticket 157), opened with P: the hunter's pets with level and perk, and a button to bring one out or put it away.
    /// The choice goes to the world as <see cref="PlayerAction.SetPet"/>, which refuses it in the middle of a fight.
    /// </summary>
    public sealed class PetMenu : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private bool _open;
        private GUIStyle _title, _text;

        public bool IsOpen => _open;

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            var was = _open;
            if (keyboard.pKey.wasPressedThisFrame) _open = !_open;
            else if (_open && keyboard.escapeKey.wasPressedThisFrame) _open = false;
            if (_open == was || _camera == null) return;
            if (_open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: _runner.PlaysOffline);
        }

        public void Choose(string petId) => _runner.RequestAction(_runner.LocalPlayerId.Value, PlayerAction.SetPet(petId));

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin();
            if (!_open || _runner == null || _runner.World == null) return;
            var me = _runner.LocalPlayerId;
            if (!me.HasValue || !_runner.World.HasPlayer(me.Value)) return;
            _title ??= new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            _text ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            var state = _runner.World.GetPlayer(me.Value);
            var area = new Rect((UiScale.Width - 620f) / 2f, 160f, 620f, 120f + 54f * Mathf.Max(1, state.Pets.Count));
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 18, area.y + 12, area.width - 36, area.height - 24));
            GUILayout.Label("Pets", _title);
            if (state.Pets.Count == 0) GUILayout.Label("No pets yet. Offer a wild animal its favourite food, or finish a gate that gives one.", _text);
            foreach (var pet in state.Pets)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{pet.Definition.Name}  Lv {pet.Level}  {pet.Definition.Description}", _text, GUILayout.Width(440));
                if (GUILayout.Button(pet.IsOut ? "Put away" : "Bring out", GUILayout.Height(40))) Choose(pet.IsOut ? null : pet.Definition.Id);
                GUILayout.EndHorizontal();
            }
            GUILayout.Label("[P] or [Esc] to close", _text);
            GUILayout.EndArea();
        }
    }
}
