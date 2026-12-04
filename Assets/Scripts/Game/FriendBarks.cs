using System.Collections.Generic;
using HunterSystem.Netcode;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// A friend speaks up during a run (ticket 52): on entering a gate's first room, and on clearing it, one friend who is in the
    /// party says a short line (<see cref="FriendLinesAsset"/>) across the top of the screen for a few seconds. It never stops the
    /// game. With no friend in the party, nobody speaks. Friends are known by the names the world carries, so guests hear them too.
    /// </summary>
    public sealed class FriendBarks : MonoBehaviour
    {
        private const float ShownSeconds = 5f;

        private SimulationRunner _runner;
        private int _turn;
        private float _until;
        private string _speaker, _text;
        private GUIStyle _box, _name;

        /// <summary>What is on screen now, as "Name: line", or null (for tests).</summary>
        public string Showing => Time.unscaledTime < _until ? $"{_speaker}: {_text}" : null;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void LateUpdate()
        {
            if (_runner == null || _runner.World == null || _runner.Content == null) return;
            var lines = _runner.Content.FriendLines;
            if (lines == null) return;
            foreach (var e in _runner.FrameEvents)
            {
                if (e is RoomEntered entered && entered.Room == 0) Say(lines, FriendMoment.EnteringGate);
                else if (e is GateCleared) Say(lines, FriendMoment.ClearingGate);
            }
        }

        /// <summary>One friend in the party says their line for <paramref name="moment"/>; they take turns.</summary>
        public void Say(FriendLinesAsset lines, FriendMoment moment)
        {
            var world = _runner.World;
            var friends = new List<(string name, string classId)>();
            foreach (var id in world.PlayerIds)
            {
                var name = world.GetPlayer(id).Name;
                var classId = FriendCast.ClassOf(name);
                if (classId != null) friends.Add((name, classId));
            }
            for (var i = 0; i < friends.Count; i++)
            {
                var (name, classId) = friends[(_turn + i) % friends.Count];
                var text = lines.LineFor(classId, moment, _turn);
                if (text == null) continue;
                _turn++;
                _speaker = name;
                _text = text;
                _until = Time.unscaledTime + ShownSeconds;
                return;
            }
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin();
            if (Time.unscaledTime >= _until || Event.current.type != EventType.Repaint) return;
            if (_box == null)
            {
                _box = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
                _name = new GUIStyle(_box) { fontStyle = FontStyle.Bold };
            }
            var width = Mathf.Min(760f, UiScale.Width - 40f);
            var area = new Rect((UiScale.Width - width) / 2f, 24f, width, 52f);
            GUI.Box(area, GUIContent.none);
            GUI.Label(new Rect(area.x + 14, area.y + 6, 110, 40), _speaker, _name);
            GUI.Label(new Rect(area.x + 126, area.y + 6, area.width - 140, 40), _text, _box);
        }
    }
}
