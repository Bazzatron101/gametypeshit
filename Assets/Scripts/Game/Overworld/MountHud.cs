using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// Says what is happening with the horse (tickets 42, 156), which otherwise gives no sign: when the
    /// character gets one, and, when R does nothing, why (no mount yet, mid-jump or mid-attack, in a gate). Added by <see cref="OverworldScene"/>.
    /// </summary>
    public sealed class MountHud : MonoBehaviour
    {
        private const float ShowSeconds = 4f;

        private SimulationRunner _runner;
        private bool? _hadMount;
        private string _message;
        private float _until;
        private GUIStyle _style;

        private void Update()
        {
            if (_runner == null) _runner = FindAnyObjectByType<SimulationRunner>();
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            var state = world.GetPlayer(me.Value);

            if (_hadMount == false && state.HasMount) Show("You have a horse now. Press R to ride.");
            _hadMount = state.HasMount;

            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.rKey.wasPressedThisFrame) return;
            if (state.IsMounted) return;
            switch (world.WhyCannotMount(me.Value))
            {
                case MountBlock.NoMount:
                    Show(Debug.isDebugBuild ? "You have no horse yet. Press F2 to allow it (testing), or reach D rank." : "You have no horse yet. It comes with the D-rank promotion.");
                    break;
                case MountBlock.Busy:
                    Show("Finish your jump, attack or dodge, then press R to ride.");
                    break;
                case MountBlock.NotInOverworld:
                    Show("You can only ride in the open world, not inside gates.");
                    break;
            }
        }

        private void Show(string message)
        {
            _message = message;
            _until = Time.unscaledTime + ShowSeconds;
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (_message == null || Time.unscaledTime > _until) return;
            _style ??= new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            GUI.Box(new Rect(UiScale.Width / 2f - 300f, UiScale.Height - 160f, 600f, 48f), _message, _style);
        }
    }
}
