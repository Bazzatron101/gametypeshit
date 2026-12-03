using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// The gate on screen: its name and progress along the top, short notices for what happens in
    /// it (a checkpoint reached, a teammate brought back, a wipe), and, while the local player is
    /// down, what they can do about it. Solo that is a button (or Enter) to revive at the latest
    /// checkpoint, or to start the gate again once the revives are spent. In co-op there is
    /// nothing to press: they wait for a teammate to reach a checkpoint.
    /// </summary>
    public sealed class GateHud : MonoBehaviour
    {
        private const float NoticeSeconds = 4f;

        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private GUIStyle _title, _label, _button, _notice;
        private string _noticeText;
        private float _noticeUntil;
        private bool _cursorFreed;

        /// <summary>The notice on screen now, or null (for tests).</summary>
        public string CurrentNotice => Time.time < _noticeUntil ? _noticeText : null;

        /// <summary>True while the local player is down in a gate and the panel is up (for tests).</summary>
        public bool DeathPanelOpen { get; private set; }

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private PlayerId? Me => _runner != null ? _runner.LocalPlayerId : null;

        private GateState Gate => _runner != null && _runner.World != null ? _runner.World.Gate : null;

        private void Update()
        {
            var down = IsLocalPlayerDown();
            if (down != DeathPanelOpen) SetDeathPanel(down);
            if (down && Gate.IsSolo && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) Respawn();
        }

        private bool IsLocalPlayerDown()
        {
            var gate = Gate;
            var me = Me;
            return gate != null && me.HasValue && _runner.World.HasPlayer(me.Value) && _runner.World.GetPlayer(me.Value).IsDefeated;
        }

        /// <summary>The panel has a button, so the cursor is freed while it is up and captured again after (as the stat screen does).</summary>
        private void SetDeathPanel(bool open)
        {
            DeathPanelOpen = open;
            if (_camera == null) return;
            if (open)
            {
                _cursorFreed = true;
                _camera.ReleaseCursorForMenu(this);
            }
            else if (_cursorFreed)
            {
                _cursorFreed = false;
                _camera.EndMenu(this, recapture: true);
            }
        }

        /// <summary>Asks to come back: a revive, or a fresh attempt when none are left. Only the solo rule answers it.</summary>
        public void Respawn()
        {
            var me = Me;
            if (me.HasValue) _runner.RequestRespawn(me.Value);
        }

        private void LateUpdate()
        {
            var gate = Gate;
            if (gate != null) _gateName = gate.Definition.Name;
            if (gate == null) _boss = null;
            else FindBoss();
            if (_runner == null || _runner.World == null) return;
            var me = Me;
            foreach (var e in _runner.FrameEvents)
            {
                if (e is RoomEntered room && room.Room == 0) _rewardShown = false;
                switch (e)
                {
                    case CheckpointActivated c when gate != null:
                        Notify($"Checkpoint {c.Checkpoint + 1} of {gate.Layout.Checkpoints.Count} reached.");
                        break;
                    case PlayerRevived r when r.Player == me:
                        Notify(r.RevivesLeft == PlayerRevived.NoLimit
                            ? "A teammate reached a checkpoint. You are back."
                            : $"Revived. {r.RevivesLeft} of {gate?.Definition.SoloRevives ?? 3} revives left.");
                        break;
                    case PlayerRevived r:
                        Notify($"Player {r.Player.Value} is back at the checkpoint.");
                        break;
                    case GateWiped _:
                        Notify("The party fell. Back to the last checkpoint; unfinished rooms have refilled.");
                        break;
                    case GateRestarted g:
                        Notify($"Out of revives. The gate starts again (attempt {g.Attempt}).");
                        break;
                    case GateCleared _:
                        Notify($"{_gateName} cleared.");
                        break;
                    case BossEnraged b:
                        Notify($"{_runner.World.GetEnemy(b.Enemy).Definition.Name} is enraged! It strikes faster, and help has arrived.");
                        break;
                    case RaidShieldRaised r:
                        Notify(r.Crystals == 1
                            ? "The boss is shielded. Break the crystal to bring it down."
                            : $"The boss is shielded. Split up and break all {r.Crystals} crystals together.");
                        break;
                    case RaidCrystalsRegrew _:
                        Notify("Too slow: the broken crystals have grown back. Break them together.");
                        break;
                    case RaidShieldBroken _:
                        Notify("The shield is down! Attack!");
                        break;
                    case RaidFinalPhase _:
                        Notify("The boss is gathering its power. When the floor glows red, get into the green shelter.");
                        break;
                    case RaidBlastLanded blast when blast.Caught > 0:
                        Notify(blast.Caught == 1 ? "One hunter was caught outside the shelter." : $"{blast.Caught} hunters were caught outside the shelter.");
                        break;
                    case ReturnedToHub home:
                        if (!_rewardShown) Notify(_scrollLine.Length > 0 ? _scrollLine : home.Cleared ? "Back in the hub." : "You left the gate. Back in the hub.", _scrollLine.Length > 0 ? _scrollIconId : null);
                        _scrollLine = "";
                        _scrollIconId = null;
                        break;
                    case GateRewardGranted spoils when spoils.Player == me && spoils.Source.HasValue && spoils.Reward != null: // an elite's loot (ticket 68)
                        Notify(spoils.IsDuplicate ? $"Elite's spoils: a duplicate {spoils.Reward.Name}, to sell at a store."
                            : spoils.Gear != null ? $"Elite's spoils: {spoils.Gear.Name} ({spoils.Gear.Rarity} {GearPanel.SlotName(spoils.Gear.Slot)}). Press I to see your gear."
                            : $"Elite's spoils: {spoils.Reward.Name}, kept on your hunter.", spoils.Reward.Id, ItemIcons.Frame(spoils.Gear));
                        break;
                    case GateRewardGranted found when found.Player == me && !found.Source.HasValue && found.Reward is ScrollDefinition: // a scroll: its own line on top of the usual reward (tickets 114, 115)
                    {
                        var line = found.IsDuplicate ? $"A duplicate {found.Reward.Name}, to sell or hand on."
                            : $"You found {found.Reward.Name}. Press I to read it.";
                        if (_rewardShown) Notify(_noticeText + "  " + line, _noticeIconId ?? found.Reward.Id, _noticeIconFrame); else _scrollLine += (_scrollLine.Length > 0 ? "  " : "") + line;
                        _scrollIconId ??= found.Reward.Id;
                        break;
                    }
                    case GateRewardGranted r when r.Player == me && !r.Source.HasValue:
                        Notify((r.Reward == null ? $"{_gateName} cleared."
                            : r.IsDuplicate ? $"{_gateName} cleared.  A duplicate {r.Reward.Name}: sell it at a store, such as the {CheapestStoreName()} in the hub."
                            : r.Gear != null ? $"{_gateName} cleared.  Reward: {r.Gear.Name} ({r.Gear.Rarity} {GearPanel.SlotName(r.Gear.Slot)}). Press I to see your gear."
                            : $"{_gateName} cleared.  Reward: {r.Reward.Name}, kept on your hunter.") + (_scrollLine.Length > 0 ? "  " + _scrollLine : ""),
                            r.Reward?.Id ?? _scrollIconId, ItemIcons.Frame(r.Gear));
                        _scrollLine = "";
                        _scrollIconId = null;
                        _rewardShown = true;
                        break;
                }
            }
        }

        private string _gateName = "The gate";
        private string _scrollLine = "";
        private string _scrollIconId;

        /// <summary>The store a new player is sure to find: the one in the hub that pays least (the guild's).</summary>
        private string CheapestStoreName()
        {
            var world = _runner.World;
            var store = world.Shops.Where(s => world.Hub != null && world.Hub.Floor.Contains(s.Position)).OrderBy(s => s.SellPercent).FirstOrDefault();
            return store != null ? store.Name : "guild's store";
        }
        private bool _rewardShown;

        /// <param name="iconId">An item to show beside the line (ticket 152: a reward's picture), or null.</param>
        private void Notify(string text, string iconId = null, Color? iconFrame = null)
        {
            _noticeText = text;
            _noticeIconId = iconId;
            _noticeIconFrame = iconFrame;
            _noticeUntil = Time.time + NoticeSeconds;
        }

        private string _noticeIconId;
        private Color? _noticeIconFrame;

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            var gate = Gate;
            if (gate == null) return;
            EnsureStyles();

            var cleared = 0;
            var rooms = gate.Layout.Rooms.Count;
            for (var i = 0; i < rooms; i++) if (gate.RoomState(i) == RoomState.Cleared) cleared++;
            var header = $"{gate.Definition.Name}    Rooms cleared {cleared}/{rooms}    Checkpoint {gate.LatestCheckpoint + 1}/{gate.Layout.Checkpoints.Count}";
            if (gate.IsSolo && Me.HasValue) header += $"    Revives {gate.RevivesLeft(Me.Value)}/{gate.Definition.SoloRevives}";
            GUI.Label(new Rect(0, 10, UiScale.Width, 26), header, _title);

            if (CurrentNotice != null)
            {
                GUI.Label(new Rect(0, 40, UiScale.Width, 24), CurrentNotice, _notice);
                if (_noticeIconId != null) // the reward's picture, just left of the centred line (ticket 152)
                {
                    var width = Mathf.Min(_notice.CalcSize(new GUIContent(CurrentNotice)).x, UiScale.Width);
                    ItemIcons.Draw(new Rect((UiScale.Width - width) / 2f - 34f, 37f, 30f, 30f), _noticeIconId, _noticeIconFrame);
                }
            }
            DrawBossBar();
            DrawRaid(gate);
            DrawWayHome(gate);
            if (DeathPanelOpen) DrawDeathPanel(gate);
        }

        /// <summary>The boss's name and health across the top while it is out and standing.</summary>
        private void DrawBossBar()
        {
            if (!_boss.HasValue || !_runner.World.HasEnemy(_boss.Value)) return;
            {
                var enemy = _runner.World.GetEnemy(_boss.Value);
                var width = Mathf.Min(560f, UiScale.Width - 40f);
                var area = new Rect((UiScale.Width - width) / 2f, 70, width, 18);
                var shielded = Gate?.Raid != null && Gate.Raid.IsBossShielded;
                var title = enemy.Definition.Name + (shielded ? "  (SHIELDED)" : enemy.IsEnraged ? "  (ENRAGED)" : "");
                GUI.Label(new Rect(area.x, area.y - 22, width, 20), title, _title);
                GUI.Box(area, GUIContent.none);
                var fill = new Rect(area.x + 2, area.y + 2, (width - 4) * enemy.Health / (float)enemy.MaxHealth, area.height - 4);
                var old = GUI.color;
                GUI.color = shielded ? new Color(0.45f, 0.85f, 1f) : enemy.IsEnraged ? new Color(1f, 0.35f, 0.2f) : new Color(0.85f, 0.15f, 0.15f);
                GUI.DrawTexture(fill, Texture2D.whiteTexture);
                GUI.color = old;
            }
        }

        /// <summary>
        /// A raid's state under the boss bar (ticket 29): the crystals while the shield is up, the countdown while a
        /// blast is coming. Never culled.
        /// </summary>
        private void DrawRaid(GateState gate)
        {
            var raid = gate.Raid;
            if (raid == null || !_boss.HasValue) return;
            var line = RaidLine(raid, _runner.World);
            if (line == null) return;
            var old = GUI.color;
            GUI.color = raid.Shelter.HasValue ? new Color(1f, 0.55f, 0.45f) : new Color(0.6f, 0.9f, 1f);
            GUI.Label(new Rect(0, 94, UiScale.Width, 24), line, _title);
            GUI.color = old;
        }

        /// <summary>What the raid asks of the party now, in one line; null when it asks nothing special.</summary>
        public static string RaidLine(RaidState raid, SimulationWorld world)
        {
            if (raid.SecondsUntilBlast.HasValue)
                return $"BLAST IN {Mathf.CeilToInt(raid.SecondsUntilBlast.Value)}  -  get into the green shelter!";
            if (raid.Phase != RaidPhase.Shielded) return null;
            var total = raid.Crystals.Count;
            var broken = 0;
            foreach (var id in raid.Crystals) if (!world.HasEnemy(id) || world.GetEnemy(id).IsDefeated) broken++;
            var line = $"Crystals broken {broken}/{total}";
            var regrow = raid.SecondsUntilRegrow;
            if (regrow.HasValue) line += $"  -  the rest within {Mathf.CeilToInt(regrow.Value)} s, or they grow back";
            return line;
        }

        private float _confirmLeaveUntil;

        /// <summary>After a clear, the countdown home; for the host, a way to leave the run at any time (two clicks).</summary>
        private void DrawWayHome(GateState gate)
        {
            if (_runner.World.Hub == null) return;
            var home = gate.SecondsUntilReturn;
            if (home.HasValue)
                GUI.Label(new Rect(0, UiScale.Height - 150, UiScale.Width, 24),
                    $"The way home is open: walk into the portal, or you return in {Mathf.CeilToInt(home.Value)} s.", _title);
            if (_runner.Host == null) return;
            var confirming = Time.unscaledTime < _confirmLeaveUntil;
            var label = confirming ? (gate.IsCleared ? "Go home now?" : "Leave? This run is lost.") : "Leave gate";
            if (GUI.Button(new Rect(UiScale.Width - 196, 12, 180, 30), label, _button))
            {
                if (!confirming) _confirmLeaveUntil = Time.unscaledTime + 4f;
                else
                {
                    _confirmLeaveUntil = 0f;
                    _runner.World.LeaveGate();
                }
            }
        }

        /// <summary>The standing boss whose health bar is up, if any; found each frame.</summary>
        private EnemyId? _boss;

        private void FindBoss()
        {
            _boss = null;
            var world = _runner.World;
            foreach (var id in world.EnemyIds)
            {
                var enemy = world.GetEnemy(id);
                if (!enemy.IsBoss || enemy.IsDefeated) continue;
                _boss = id;
                return;
            }
        }

        /// <summary>True while a boss's health bar is on screen (for tests).</summary>
        public bool BossShown => _boss.HasValue;

        private void DrawDeathPanel(GateState gate)
        {
            var area = new Rect(UiScale.Width / 2f - 220, UiScale.Height / 2f - 80, 440, 160);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label("YOU HAVE FALLEN", _title);
            GUILayout.Space(8);
            if (gate.IsSolo)
            {
                var left = gate.RevivesLeft(Me.Value);
                GUILayout.Label(left > 0
                    ? $"You can get up at the last checkpoint. {left} of {gate.Definition.SoloRevives} revives left."
                    : "No revives left. The gate starts again from the entrance; you keep your levels and XP.", _label);
                GUILayout.Space(8);
                if (GUILayout.Button(left > 0 ? "Revive at the checkpoint  [Enter]" : "Start the gate again  [Enter]", _button, GUILayout.Height(34))) Respawn();
            }
            else
            {
                var wipe = gate.SecondsUntilWipe;
                GUILayout.Label(wipe.HasValue
                    ? $"The whole party is down. Back to the last checkpoint in {Mathf.CeilToInt(wipe.Value)}..."
                    : "You will be back when a teammate reaches a checkpoint.", _label);
            }
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _notice = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 14 };
        }
    }
}
