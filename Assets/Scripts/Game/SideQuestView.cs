using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Side quests on screen (ticket 161): the people who ask, as placeholder figures standing in their villages (press E beside one to hear them out or hand
    /// in an errand), and a journal (J) listing what is on offer, taken and done, from which a quest can also be taken at the gate board. The world decides
    /// everything: this only sends <see cref="PlayerAction.SideQuest"/>. Nothing here ever says a skipped quest was only for the player's own sake.
    /// </summary>
    public sealed class SideQuestView : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private readonly Dictionary<string, GameObject> _givers = new Dictionary<string, GameObject>();
        private bool _open;
        private GUIStyle _title, _text, _prompt;

        public bool IsOpen => _open;

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private string TextFor(string questId, bool thanks)
        {
            var asset = _runner.Content != null ? _runner.Content.SideQuests.FirstOrDefault(q => q != null && q.Id == questId) : null;
            return asset == null ? "" : thanks ? asset.ThanksText : asset.OfferText;
        }

        private string NameOf(SideQuestDefinition quest)
        {
            var asset = _runner.Content != null ? _runner.Content.SideQuests.FirstOrDefault(q => q != null && q.Id == quest.Id) : null;
            return asset != null && !string.IsNullOrEmpty(asset.DisplayName) ? asset.DisplayName : quest.Name ?? quest.Id;
        }

        private void Update()
        {
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null) return;
            foreach (var quest in world.SideQuestList)
            {
                var at = world.SideQuestGiverPosition(quest);
                if (!at.HasValue) continue;
                var visible = world.SideQuestStateOf(quest.Id) != 0 || world.IsSideQuestOffered(quest.Id);
                if (!_givers.TryGetValue(quest.Id, out var figure) || figure == null)
                {
                    figure = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    figure.name = "Quest giver " + quest.Id + "_AI";
                    Destroy(figure.GetComponent<Collider>());
                    figure.GetComponent<Renderer>().material.color = new Color(0.85f, 0.7f, 0.3f);
                    _givers[quest.Id] = figure;
                }
                figure.SetActive(visible && !world.HasTownspersonFor(quest.Id)); // a townsperson asks it now (ticket 171): they are drawn as one
                figure.transform.position = new Vector3(at.Value.X, at.Value.Y + 1f, at.Value.Z);
            }
            if (!me.HasValue || !world.HasPlayer(me.Value)) return;
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys == null) return;
            var was = _open;
            if (keys.jKey.wasPressedThisFrame) _open = !_open;
            else if (_open && keys.escapeKey.wasPressedThisFrame) _open = false;
            if (_open != was && _camera != null)
            {
                if (_open) _camera.ReleaseCursorForMenu(this);
                else _camera.EndMenu(this, recapture: _runner.PlaysOffline);
            }
            if (keys.eKey.wasPressedThisFrame && !_open)
            {
                var quest = Nearby(world, me.Value);
                if (quest != null) _runner.RequestAction(me.Value, PlayerAction.SideQuest(quest.Id));
            }
        }

        /// <summary>The quest whose giver the local hunter stands beside and that can be acted on now (offered, or an errand to hand in).</summary>
        private SideQuestDefinition Nearby(SimulationWorld world, PlayerId me)
        {
            foreach (var quest in world.SideQuestList)
            {
                var at = world.SideQuestGiverPosition(quest);
                if (!at.HasValue || !world.IsAtSideQuestGiver(me, quest)) continue;
                var state = world.SideQuestStateOf(quest.Id);
                if (state == 0 ? world.IsSideQuestOffered(quest.Id) : state != SimulationWorld.SideQuestDone && quest.HasErrand) return quest;
            }
            return null;
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin();
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            _title ??= new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
            _text ??= new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _prompt ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            if (!_open)
            {
                var near = Nearby(world, me.Value);
                if (near == null)
                {
                    var thanked = world.SideQuestList.FirstOrDefault(q => world.SideQuestStateOf(q.Id) == SimulationWorld.SideQuestDone && world.SideQuestGiverPosition(q).HasValue && world.IsAtSideQuestGiver(me.Value, q) && !q.OnBoard);
                    if (thanked != null) GUI.Label(new Rect(UiScale.Width / 2f - 300f, UiScale.Height * 0.66f, 600f, 60f), $"{thanked.Giver}: {TextFor(thanked.Id, true)}", _prompt); // the helped person has something else to say (ticket 162)
                }
                if (near != null)
                {
                    var state = world.SideQuestStateOf(near.Id);
                    GUI.Label(new Rect(UiScale.Width / 2f - 300f, UiScale.Height * 0.66f, 600f, 30f), state == 0 ? $"Press E to hear {near.Giver} out: {NameOf(near)}" : $"Press E to hand in: {NameOf(near)}", _prompt);
                }
                return;
            }
            var quests = world.SideQuestList;
            var area = new Rect((UiScale.Width - 680f) / 2f, 140f, 680f, 120f + 96f * Mathf.Max(1, quests.Count));
            GUI.Box(area, GUIContent.none);
            GUI.Box(area, GUIContent.none);
            GUILayout.BeginArea(new Rect(area.x + 18, area.y + 12, area.width - 36, area.height - 24));
            GUILayout.Label("Side quests", _title);
            foreach (var quest in quests)
            {
                var state = world.SideQuestStateOf(quest.Id);
                if (state == 0 && !world.IsSideQuestOffered(quest.Id)) continue;
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label($"{NameOf(quest)}  ({quest.Rank}){(quest.Solo ? "  solo" : "")}  {(state == 0 ? "on offer" : state == SimulationWorld.SideQuestDone ? "done" : "taken")}", _text);
                GUILayout.Label(TextFor(quest.Id, state == SimulationWorld.SideQuestDone), _text);
                var canAct = state == 0 || (state != SimulationWorld.SideQuestDone && quest.HasErrand);
                if (canAct && world.IsAtSideQuestGiver(me.Value, quest) && GUILayout.Button(state == 0 ? "Take it" : "Hand in", GUILayout.Height(28)))
                    _runner.RequestAction(me.Value, PlayerAction.SideQuest(quest.Id));
                GUILayout.EndVertical();
            }
            GUILayout.Label("[J] or [Esc] to close", _text);
            GUILayout.EndArea();
        }
    }
}
