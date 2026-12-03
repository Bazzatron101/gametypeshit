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

        /// <summary>Votes for a meal at the camp or at the entrance (ticket 135); a null id is plain food.</summary>
        public void VoteMeal(string mealId)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestAction(me.Value, PlayerAction.MealVote(mealId));
        }

        private static string BuffText(System.Collections.Generic.IEnumerable<StatBonus> buff) => string.Join(", ", buff.Select(b => $"+{b.Amount} {b.Stat}"));

        /// <summary>The meal buttons: each meal the party carries with its servings and buff, and plain food.</summary>
        private void MealChoices(SimulationWorld world, PlayerId me, System.Collections.Generic.IReadOnlyDictionary<PlayerId, string> votes, int hunters)
        {
            votes.TryGetValue(me, out var mine);
            foreach (var meal in world.PartyMealSupply())
            {
                var short1 = meal.Servings < hunters ? $"  (short: {meal.Servings * 100 / System.Math.Max(1, hunters)}% buff and healing)" : "";
                GUILayout.BeginHorizontal();
                ItemIcons.Layout(meal.Id, 28f); // ticket 152
                if (GUILayout.Button($"{(mine == meal.Id ? "> " : "")}{meal.Name}: {meal.Servings} serving{(meal.Servings == 1 ? "" : "s")}, {BuffText(meal.Buff)}{short1}", _button)) VoteMeal(meal.Id);
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button($"{(mine == "skip" ? "> " : "")}Plain food (no buff)", _button)) VoteMeal(null);
        }

        public void Vote(bool camp)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestAction(me.Value, PlayerAction.CampVote(camp));
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (Time.unscaledTime < _fadeUntil)
            {
                var alpha = Mathf.Clamp01(Mathf.Min(1f, (_fadeUntil - Time.unscaledTime) * 2f));
                var previous = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, alpha);
                GUI.DrawTexture(new Rect(0, 0, UiScale.Width, UiScale.Height), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world != null && me.HasValue && world.HasGate && world.HasPlayer(me.Value)) DrawMealStatus(world, me.Value);
            IsOpen = world != null && me.HasValue && world.HasGate && world.Gate.CampVoteOpen && world.HasPlayer(me.Value);
            if (!IsOpen) return;
            EnsureStyles();

            var forecast = world.ForecastCamp();
            var votes = world.CampVotes;
            var area = new Rect(UiScale.Width / 2f - 260, UiScale.Height / 2f - 190, 520, 380);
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
            var supply = world.PartyMealSupply();
            if (supply.Count > 0)
            {
                GUILayout.Space(4);
                GUILayout.Label("Eat a meal? The party picks one; a tie goes to the host.", _label);
                MealChoices(world, me.Value, world.CampMealVotes, forecast.Hunters);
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

        /// <summary>The meal you are under, in a corner, and the vote on a meal before the first floor (ticket 135).</summary>
        private void DrawMealStatus(SimulationWorld world, PlayerId me)
        {
            EnsureStyles();
            var state = world.GetPlayer(me);
            if (state.MealName != null)
            {
                var stats = string.Join(", ", System.Enum.GetValues(typeof(Stat)).Cast<Stat>().Where(s => state.MealStats[s] != 0).Select(s => $"+{state.MealStats[s]} {s}"));
                GUI.Label(new Rect(12, UiScale.Height - 54, 520, 24), $"Meal: {state.MealName} ({stats}{(state.MealPercent < 100 ? $", {state.MealPercent}% of its buff" : "")})", _label);
            }
            if (!world.IsEntranceMealOpen || world.IsCampVoteOpen) return;
            var hunters = world.PlayerIds.Count(i => !world.GetPlayer(i).IsAway);
            GUILayout.BeginArea(new Rect(UiScale.Width - 380, 80, 360, 300), GUI.skin.box);
            GUILayout.Label("EAT BEFORE YOU GO IN?", _title);
            GUILayout.Label("A meal's buff lasts to the first camp. No healing, no ration used toward a camp.", _label);
            MealChoices(world, me, world.EntranceMealVotes, hunters);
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
