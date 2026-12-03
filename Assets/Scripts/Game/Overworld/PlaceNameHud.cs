using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Names a place as the player walks into it, with what it lives by (ticket 85): "Pinewatch, a lumber village".
    /// Until there is a map, this is where a place's trade is named. Added by <see cref="OverworldScene"/>.
    /// </summary>
    public sealed class PlaceNameHud : MonoBehaviour
    {
        private const float ShowSeconds = 4f;

        private SimulationRunner _runner;
        private OverworldScene _scene;
        private OverworldAsset.SettlementData _inside;
        private bool _started;
        private string _message;
        private float _until;
        private GUIStyle _style;

        private void Update()
        {
            if (_runner == null) _runner = FindAnyObjectByType<SimulationRunner>();
            if (_scene == null) _scene = GetComponent<OverworldScene>();
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            var overworld = _scene != null ? _scene.Overworld : null;
            if (world == null || overworld == null || !me.HasValue || !world.HasPlayer(me.Value) || !world.InOverworld) return;
            var at = world.GetPlayer(me.Value).Position;
            var place = overworld.SettlementAt(at.X, at.Z);
            // Named on the way in, not where the player starts.
            if (place != null && place != _inside && _started)
            {
                _message = place.Title;
                var level = world.TownLevel(place.label); // how far the town has grown, and what the war still shows (ticket 91)
                var damage = world.TownWarDamagePercent(place.label);
                _message += $"  (level {level}{(damage > 0 ? $", {damage}% war damage" : "")})";
                _until = Time.unscaledTime + ShowSeconds;
            }
            _inside = place;
            _started = true;
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (_message == null || Time.unscaledTime > _until) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            var fade = Mathf.Clamp01((_until - Time.unscaledTime) / 0.8f);
            var colour = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, fade);
            GUI.Label(new Rect(0f, 70f, UiScale.Width, 40f), _message, _style);
            GUI.color = colour;
        }
    }
}
