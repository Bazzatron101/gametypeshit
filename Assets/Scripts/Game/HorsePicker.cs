using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Asks the hunter for their horse's coat once, when they have a horse and have not chosen one (ticket 156): after the D-rank
    /// promotion grants it, or the first time a saved hunter who already had a mount plays on. The choice is saved with the hunter
    /// and others see it. Never opens inside a gate. Escape leaves it for later; the horse is drawn in the first coat until then.
    /// </summary>
    public sealed class HorsePicker : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private bool _holdingCursor;
        private bool _putOff;
        private GUIStyle _title, _text, _name;

        /// <summary>True while the picker is on screen.</summary>
        public bool IsOpen
        {
            get
            {
                var world = _runner != null ? _runner.World : null;
                var me = _runner != null ? _runner.LocalPlayerId : null;
                if (_putOff || world == null || !me.HasValue || !world.HasPlayer(me.Value) || !(world.InHub || world.InOverworld)) return false;
                var state = world.GetPlayer(me.Value);
                return state.HasMount && state.HorseCoat == 0;
            }
        }

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame && IsOpen) _putOff = true;
            if (_camera == null || IsOpen == _holdingCursor) return;
            _holdingCursor = IsOpen;
            if (_holdingCursor) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: _runner.PlaysOffline);
        }

        /// <summary>Picks coat <paramref name="coat"/> (1 up) for the local hunter's horse.</summary>
        public void Choose(int coat) => _runner.RequestAction(_runner.LocalPlayerId.Value, PlayerAction.ChooseHorseCoat(coat));

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (!IsOpen) return;
            if (_title == null)
            {
                _title = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
                _text = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
                _name = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold };
            }
            var coats = Mathf.Min(HorseCoats.Count, _runner.World.HorseCoatCount);
            var width = Mathf.Min(620f, UiScale.Width - 40f);
            var area = new Rect((UiScale.Width - width) / 2f, (UiScale.Height - 250f) / 2f, width, 250f);
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 18, area.y + 12, area.width - 36, area.height - 24));
            GUILayout.Label("Choose your horse's coat", _title);
            GUILayout.Label("The guild has a horse for you. Its coat is yours to pick, once. Everyone sees it.  [Esc] later", _text);
            GUILayout.Space(10);
            var previous = GUI.backgroundColor;
            for (var i = 1; i <= coats; i++)
            {
                GUI.backgroundColor = HorseCoats.Colour(i);
                if (GUILayout.Button(HorseCoats.Name(i), _name, GUILayout.Height(30))) Choose(i);
            }
            GUI.backgroundColor = previous;
            GUILayout.EndArea();
        }
    }
}
