using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The camp screen (ticket 120): when the whole party stands on a staircase it opens for everyone with the supplies, a warning if the camp
    /// would be poor, Camp and Push on buttons, and how each hunter has voted. A camp that is made fades to black for a moment (the rest)
    /// while the party moves on. Votes go to the simulation as commands, so the host decides.
    /// </summary>
    public sealed class CampPanel : MonoBehaviour
    {
        private SimulationRunner _runner;
        private GUIStyle _title, _label, _warn, _button;
        private float _fadeUntil;
        private const float FadeSeconds = 2.5f;

        /// <summary>True while the vote is on screen (for tests).</summary>
        public bool IsOpen { get; private set; }

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void LateUpdate()
        {
            if (_runner == null) return;
            foreach (var e in _runner.FrameEvents)
                if (e is CampMade) _fadeUntil = Time.unscaledTime + FadeSeconds;
        }

        public void Vote(bool camp)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestSale(me.Value, camp ? "camp:yes" : "camp:no");
        }

        private void OnGUI()
        {
            if (Time.unscaledTime < _fadeUntil)
            {
                var alpha = Mathf.Clamp01(Mathf.Min(1f, (_fadeUntil - Time.unscaledTime) * 2f));
                var previous = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, alpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            IsOpen = world != null && me.HasValue && world.HasGate && world.Gate.CampVoteOpen && world.HasPlayer(me.Value);
            if (!IsOpen) return;
            EnsureStyles();

            var forecast = world.ForecastCamp();
            var votes = world.CampVotes;
            var area = new Rect(Screen.width / 2f - 260, Screen.height / 2f - 190, 520, 380);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label(world.Gate.CampDirection > 0 ? "STAIRS DOWN" : "STAIRS UP", _title);
            GUILayout.Label("Camp here, or push on?", _label);
            GUILayout.Space(6);
            var awake = world.Gate.AwakeSeconds;
            GUILayout.Label($"Awake {(int)awake / 60} min of {(int)world.Gate.AwakeLimitSeconds / 60}{(world.Gate.IsFatigued ? "  (fatigued: a camp clears it)" : "")}", world.Gate.IsFatigued ? _warn : _label);
            GUILayout.Label($"Food: {forecast.Rations} ration{(forecast.Rations == 1 ? "" : "s")} for {forecast.Hunters} hunter{(forecast.Hunters == 1 ? "" : "s")}", _label);
            GUILayout.Label(forecast.NoGear ? "Camping gear: none" : $"Camping gear: {forecast.KitCondition}%", _label);
            if (!forecast.IsGood)
            {
                GUILayout.Space(4);
                if (forecast.ShortOfFood) GUILayout.Label($"Short of food: everyone gets {forecast.Rations * 100 / Mathf.Max(1, forecast.Hunters)}% of the rest.", _warn);
                if (forecast.NoGear) GUILayout.Label($"No camping gear: {100 - forecast.DamagePercent}% less damage through the next floor, and half the rest.", _warn);
                else if (forecast.WornGear) GUILayout.Label($"Worn gear: {100 - forecast.DamagePercent}% less damage through the next floor.", _warn);
            }
            GUILayout.Space(8);
            foreach (var id in world.PlayerIds.Where(i => !world.GetPlayer(i).IsAway))
            {
                var vote = votes.TryGetValue(id, out var camp) ? (camp ? "Camp" : "Push on") : "...";
                GUILayout.Label($"   Player {id.Value}{(id == me.Value ? " (you)" : "")}: {vote}", _label);
            }
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Camp", _button, GUILayout.Height(34))) Vote(true);
            if (GUILayout.Button("Push on", _button, GUILayout.Height(34))) Vote(false);
            GUILayout.EndHorizontal();
            GUILayout.Label("A tie goes to the host.", _label);
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _warn = new GUIStyle(_label) { normal = { textColor = new Color(1f, 0.6f, 0.25f) } };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 15 };
        }
    }
}
