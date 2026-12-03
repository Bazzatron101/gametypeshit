using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Damage numbers over enemies (ticket 47): every hit that lands shows how much it took, rising
    /// and fading, so you can tell a swing connected before there are animations. Your own hits are
    /// big and yellow; other players' and teammates' are small and white, and hidden altogether once
    /// <see cref="EffectCulling.CrowdSize"/> or more players are present (ticket 29). Shown, never simulated.
    /// </summary>
    public sealed class DamageNumbers : MonoBehaviour
    {
        public const float LifeSeconds = 0.8f;
        private const float StartHeight = 2f;
        private const float RiseMetres = 1.2f;
        private const float HiddenAfterMetres = 45f;

        /// <summary>One number in the air.</summary>
        public readonly struct Popup
        {
            public readonly EnemyId Enemy;
            public readonly int Amount;
            public readonly bool Mine;
            public readonly float BornAt;
            public readonly Vector3 Position; // where the enemy stood when hit; the number stays there
            public readonly bool Strong; // ticket 63: the hit was strong against the enemy's race
            public readonly bool Blocked, BrokeGuard; // ticket 66: the enemy's guard took it, or this hit broke the guard
            public readonly bool Healed, Interrupted; // ticket 67: a shaman healed the enemy; this hit broke its cast

            public Popup(EnemyId enemy, int amount, bool mine, float bornAt, Vector3 position, bool strong = false, bool blocked = false, bool brokeGuard = false,
                bool healed = false, bool interrupted = false)
            {
                Enemy = enemy; Amount = amount; Mine = mine; BornAt = bornAt; Position = position; Strong = strong; Blocked = blocked; BrokeGuard = brokeGuard;
                Healed = healed; Interrupted = interrupted;
            }

            /// <summary>What it says: the damage, marked when strong; "Blocked" (with what got through), "Guard broken!", "Interrupted!" or a heal.</summary>
            public string Text =>
                Healed ? $"+{Amount}"
                : Interrupted ? $"Interrupted! {Amount}"
                : BrokeGuard ? $"Guard broken! {Amount}"
                : Blocked ? (Amount > 0 ? $"Blocked {Amount}" : "Blocked")
                : Strong ? Amount + "!" : Amount.ToString();
        }

        private SimulationRunner _runner;
        private readonly List<Popup> _popups = new List<Popup>();
        private GUIStyle _mine, _others, _shadowMine, _shadowOthers, _strongMine, _strongOthers, _shadowStrongMine, _shadowStrongOthers, _blockedMine, _blockedOthers, _healed, _shadowHealed;

        /// <summary>An enemy's heal from a shaman (ticket 67) shows green, with a "+".</summary>
        public static readonly Color HealedColor = new Color(0.35f, 0.95f, 0.45f);

        /// <summary>A hit the enemy's guard took (ticket 66) shows grey, saying "Blocked".</summary>
        public static readonly Color BlockedColor = new Color(0.62f, 0.66f, 0.72f);

        /// <summary>A hit strong against the enemy's race (ticket 63) shows larger, in this colour, with a "!".</summary>
        public static readonly Color StrongColor = new Color(1f, 0.45f, 0.15f);

        /// <summary>The numbers in the air now (for tests).</summary>
        public IReadOnlyList<Popup> Popups => _popups;

        private void Start()
        {
            _runner = GetComponent<SimulationRunner>();
            if (_runner == null) _runner = FindAnyObjectByType<SimulationRunner>();
        }

        private void LateUpdate()
        {
            _popups.RemoveAll(p => Time.time - p.BornAt > LifeSeconds);
            if (_runner == null || _runner.World == null) return;
            var me = _runner.MyPlayerId;
            var present = -1; // counted once a frame, only if needed
            foreach (var e in _runner.FrameEvents)
            {
                if (e is EnemyHealed healed && healed.Amount > 0 && _runner.World.HasEnemy(healed.Target))
                {
                    // Ticket 67: a shaman's heal, in green, so you see why it is worth killing first.
                    _popups.Add(new Popup(healed.Target, healed.Amount, false, Time.time,
                        _runner.GetRenderPosition(healed.Target) + new Vector3(0f, 0.2f, 0f), healed: true));
                    continue;
                }
                if (e is not DamageDealt hit || (hit.Amount <= 0 && !hit.Blocked) || !_runner.World.HasEnemy(hit.Target)) continue;
                var mine = me.HasValue && hit.Attacker == me.Value;
                if (!mine && present < 0) present = EffectCulling.PlayersPresent(_runner.World);
                if (!EffectCulling.ShowDamageNumber(mine, present)) continue;
                // Small random spread so several numbers on one enemy do not sit on top of each other.
                var jitter = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0f, 0.3f), Random.Range(-0.35f, 0.35f));
                _popups.Add(new Popup(hit.Target, hit.Amount, mine, Time.time,
                    _runner.GetRenderPosition(hit.Target) + jitter, hit.IsStrongAgainstRace, hit.Blocked, hit.BrokeGuard, interrupted: hit.InterruptedCast));
            }
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (Event.current.type != EventType.Repaint || _popups.Count == 0) return;
            var camera = Camera.main;
            if (camera == null) return;
            EnsureStyles();

            var previous = GUI.color;
            foreach (var p in _popups)
            {
                var t = Mathf.Clamp01((Time.time - p.BornAt) / LifeSeconds);
                var at = p.Position + Vector3.up * (StartHeight + RiseMetres * (1f - (1f - t) * (1f - t))); // rises fast, then slows
                var screen = camera.WorldToScreenPoint(at);
                if (screen.z <= 0f || screen.z > HiddenAfterMetres) continue;

                var text = p.Text;
                var loud = p.Strong || p.BrokeGuard || p.Interrupted; // ticket 63: strong against its race; 66: the guard gave way; 67: a cast broken
                var style = p.Healed ? _healed : p.Blocked ? (p.Mine ? _blockedMine : _blockedOthers) : loud ? (p.Mine ? _strongMine : _strongOthers) : p.Mine ? _mine : _others;
                var shadow = p.Healed ? _shadowHealed : p.Blocked ? (p.Mine ? _shadowMine : _shadowOthers) : loud ? (p.Mine ? _shadowStrongMine : _shadowStrongOthers) : p.Mine ? _shadowMine : _shadowOthers;
                var pop = p.Mine ? 1f + 0.5f * Mathf.Clamp01(1f - t * 6f) : 1f; // your own numbers pop in big, then settle
                var size = style.CalcSize(new GUIContent(text)) * pop;
                var spot = UiScale.FromScreen(screen); // the camera's pixels in the scaled space (ticket 154)
                var rect = new Rect(spot.x - size.x / 2f, spot.y - size.y / 2f, size.x, size.y);
                var alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;

                var matrix = GUI.matrix;
                if (pop > 1f) GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), rect.center);
                var unscaled = new Rect(rect.center.x - size.x / pop / 2f, rect.center.y - size.y / pop / 2f, size.x / pop, size.y / pop);
                GUI.color = new Color(0f, 0f, 0f, alpha * 0.85f);
                GUI.Label(new Rect(unscaled.x + 2, unscaled.y + 2, unscaled.width, unscaled.height), text, shadow);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(unscaled, text, style);
                GUI.matrix = matrix;
            }
            GUI.color = previous;
        }

        private void EnsureStyles()
        {
            if (_mine != null) return;
            _mine = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            _mine.normal.textColor = new Color(1f, 0.85f, 0.2f);
            _others = new GUIStyle(_mine) { fontSize = 17 };
            _others.normal.textColor = new Color(0.92f, 0.92f, 0.92f);
            _shadowMine = new GUIStyle(_mine);
            _shadowMine.normal.textColor = Color.black;
            _shadowOthers = new GUIStyle(_others);
            _shadowOthers.normal.textColor = Color.black;
            _strongMine = new GUIStyle(_mine) { fontSize = 30 };
            _strongMine.normal.textColor = StrongColor;
            _strongOthers = new GUIStyle(_others) { fontSize = 19 };
            _strongOthers.normal.textColor = StrongColor;
            _shadowStrongMine = new GUIStyle(_strongMine);
            _shadowStrongMine.normal.textColor = Color.black;
            _shadowStrongOthers = new GUIStyle(_strongOthers);
            _shadowStrongOthers.normal.textColor = Color.black;
            _blockedMine = new GUIStyle(_mine);
            _blockedMine.normal.textColor = BlockedColor;
            _blockedOthers = new GUIStyle(_others);
            _blockedOthers.normal.textColor = BlockedColor;
            _healed = new GUIStyle(_mine) { fontSize = 22 };
            _healed.normal.textColor = HealedColor;
            _shadowHealed = new GUIStyle(_healed);
            _shadowHealed.normal.textColor = Color.black;
        }
    }
}
