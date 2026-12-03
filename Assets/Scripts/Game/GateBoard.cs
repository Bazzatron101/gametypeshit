using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// The gate board in the hub (tickets 19 and 20). Walk up to it and press E: it lists the gates
    /// (with the ones this host's world has cleared) and the guild's notice on each, shows who in the
    /// party is ready, and lets each player mark themselves ready. The host takes the party in once everyone present is ready.
    /// Readiness goes to the simulation as a command, like any input; starting is the host's.
    /// With an overworld (ticket 38) the board lists only found gates in open regions, and the same
    /// panel opens at a gate's entrance out in the world, for that gate alone.
    /// </summary>
    public sealed class GateBoard : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private GUIStyle _title, _label, _button, _intel;
        private string _message;
        private TextScenePlayer _scenes;

        /// <summary>True while the board's panel is open (for tests).</summary>
        public bool IsOpen { get; private set; }

        /// <summary>The gate whose entrance the panel was opened at, out in the world; null at the board.</summary>
        private GateSite _site;

        /// <summary>True when the local player stands close enough to read the board, or at a gate's entrance in the world.</summary>
        public bool InReach => BoardInReach || EntranceInReach != null;

        private bool BoardInReach
        {
            get
            {
                var world = _runner != null ? _runner.World : null;
                var me = _runner != null ? _runner.LocalPlayerId : null;
                if (world == null || !world.InHub || !me.HasValue || !world.HasPlayer(me.Value)) return false;
                return world.IsNearBoard(me.Value);
            }
        }

        /// <summary>The gate whose entrance the local player stands at, out in the world; null when none.</summary>
        private GateSite EntranceInReach
        {
            get
            {
                var world = _runner != null ? _runner.World : null;
                var me = _runner != null ? _runner.LocalPlayerId : null;
                if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return null;
                return world.GateEntranceNear(me.Value);
            }
        }

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private void Update()
        {
            if (IsOpen && (_site != null ? EntranceInReach != _site : !BoardInReach)) SetOpen(false); // walked away, or the party left the hub
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (_scenes == null) _scenes = FindAnyObjectByType<TextScenePlayer>();
            if (_scenes != null && _scenes.Playing != null) return; // a story scene has the screen and the keys
            if (keyboard.eKey.wasPressedThisFrame && (IsOpen || InReach)) SetOpen(!IsOpen);
            else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame) SetOpen(false);
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            _message = null;
            _site = open && !BoardInReach ? EntranceInReach : null;
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>The local player says they are ready, or not (the board's button).</summary>
        public void SetReady(bool ready)
        {
            var me = _runner.LocalPlayerId;
            if (me.HasValue) _runner.RequestReady(me.Value, ready);
        }

        /// <summary>The gate whose rank-up quest the host has ticked (ticket 109).</summary>
        private string _questGateId;

        /// <summary>The host takes the party into <paramref name="gateId"/>; false (with a message) if someone is not ready.</summary>
        public bool StartGate(string gateId)
        {
            var takeQuest = _questGateId == gateId && _runner.World.IsRankUpQuestOffered(gateId);
            if (_runner.Host == null) return false;
            var me = _runner.LocalPlayerId;
            string reason = null;
            var started = _site != null
                ? me.HasValue && _runner.World.TryStartGateAtEntrance(me.Value, out reason, takeQuest)
                : _runner.World.TryStartGateFromHub(gateId, out reason, takeQuest);
            if (started)
            {
                SetOpen(false);
                return true;
            }
            _message = reason;
            return false;
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            var world = _runner != null ? _runner.World : null;
            if (world == null || !world.InHub) return;
            EnsureStyles();
            if (!IsOpen)
            {
                if (BoardInReach) GUI.Label(new Rect(0, UiScale.Height - 120, UiScale.Width, 24), "Press E to read the gate board", _title);
                else if (EntranceInReach != null) GUI.Label(new Rect(0, UiScale.Height - 120, UiScale.Width, 24), "Press E at the gate", _title);
                return;
            }

            var me = _runner.LocalPlayerId;
            var area = new Rect(UiScale.Width / 2f - 280, UiScale.Height / 2f - 230, 560, 460);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label(_site != null ? "GATE" : "GATE BOARD", _title);
            if (world.WorldRank != null) GUILayout.Label($"The guild licenses this party at {world.WorldRank}-rank", _intel); // the host's world's rank (ticket 25)
            GUILayout.Space(6);

            GUILayout.Label("The party", _label);
            foreach (var id in world.PlayerIds)
            {
                var player = world.GetPlayer(id);
                var who = id == me ? $"Player {id.Value} (you)" : $"Player {id.Value}";
                GUILayout.Label($"   {who}  -  {(player.IsAway ? "away" : player.IsReady ? "READY" : "not ready")}", _label);
            }
            var meReady = me.HasValue && world.GetPlayer(me.Value).IsReady;
            if (GUILayout.Button(meReady ? "I'm not ready" : "I'm ready", _button, GUILayout.Height(30))) SetReady(!meReady);

            GUILayout.Space(10);
            GUILayout.Label("Gates", _label);
            var gates = _runner.Content != null ? _runner.Content.Gates.Where(g => g != null).ToList() : new System.Collections.Generic.List<GateDefinitionAsset>();
            gates = _site != null
                ? gates.Where(g => g.Id == _site.GateId).ToList() // at an entrance: this gate alone, licensed or not
                : gates.Where(g => world.IsOnBoard(g.Id)).ToList(); // the board: found gates the world is licensed for (open region, rank reached)
            var cleared = world.ClearedGates; // the host's world's clears, as every player's world knows them
            var canStart = world.CanStartGate(out var waiting);
            foreach (var gate in gates)
            {
                GUILayout.BeginHorizontal();
                var mark = cleared != null && cleared.Contains(gate.Id) ? "  (cleared)" : "";
                var rankText = string.IsNullOrEmpty(gate.Rank) ? "" : $"  [{gate.Rank}, Lv {world.GateLevel(gate.Id)}]"; // ticket 116
                GUILayout.Label($"   {gate.DisplayName}{rankText}{mark}", _label, GUILayout.Width(300));
                if (_runner.Host != null)
                {
                    GUI.enabled = canStart;
                    if (GUILayout.Button("Enter", _button, GUILayout.Height(26))) StartGate(gate.Id);
                    GUI.enabled = true;
                }
                GUILayout.EndHorizontal();
                if (_runner.Host != null && world.IsRankUpQuestOffered(gate.Id))
                {
                    var take = GUILayout.Toggle(_questGateId == gate.Id, "   Take the rank-up quest: clearing it promotes the party's rank; the boss is harder", _label);
                    _questGateId = take ? gate.Id : (_questGateId == gate.Id ? null : _questGateId);
                }
                if (!string.IsNullOrEmpty(gate.Intel)) GUILayout.Label("      " + gate.Intel, _intel);
                if (world.AreRewardsRevealed(gate.Id) && me.HasValue)
                {
                    GUILayout.Label("      Rewards:", _intel);
                    foreach (var item in world.GateRewardList(gate.Id))
                    {
                        var rarity = item is HunterSystem.Simulation.GearDefinition g ? g.Rarity.ToString() : item is HunterSystem.Simulation.ScrollDefinition sc ? "Scroll, " + sc.Rarity : "Modifier";
                        GUILayout.Label($"         {item.Name}  ({rarity}){(world.OwnsLoot(me.Value, item) ? "  - owned" : "")}", _intel);
                    }
                }
                else GUILayout.Label($"      Rewards: cleared {world.ClearCountOf(gate.Id)} of {world.RewardRevealClears} times to learn them", _intel);
                if (_site != null && !world.IsGateLicensed(gate.Id))
                    GUILayout.Label($"      The guild gives no work here yet: XP inside is {world.Overworld.UnopenedRegionXpPercent} %.", _intel);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(_message ?? (_runner.Host == null ? "The host chooses the gate."
                : canStart ? "Everyone is ready." : waiting), _label);
            GUILayout.Label("[E] or [Esc] to close", _label);
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 14 };
            _intel = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, fontStyle = FontStyle.Italic };
        }
    }
}
