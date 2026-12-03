using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// The smith's screen (ticket 130): walk up and press E. The smith's recipes and any you have found: what each makes, what it needs and what
    /// you hold, and the odds of each rarity for your next craft. Craft plays the forge minigame (ticket 146) and sends its score with the craft
    /// command; the smith buttons (ticket 131) pay for a set rarity and skip it. Crafting is a command, so the host decides; the forge is only
    /// presentation on your own machine.
    /// </summary>
    public sealed class CraftingPanel : MonoBehaviour
    {
        /// <summary>The score a craft sends with no forge run behind it (a test, or a script).</summary>
        public const int NeutralScore = 50;

        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private TextScenePlayer _scenes;
        private GUIStyle _title, _label, _button, _heading, _big;
        private Vector2 _scroll;
        private string _message = "";

        private ForgeSession _forge;
        private string _forgeRecipe, _forgePieceName;
        private bool _forgeSent, _forgeScripted;

        public bool IsOpen { get; private set; }

        /// <summary>The forge run on screen, or null (for tests).</summary>
        public ForgeSession Forge => _forge;

        public SmithDefinition InReach
        {
            get
            {
                var world = _runner != null ? _runner.World : null;
                var me = _runner != null ? _runner.LocalPlayerId : null;
                if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return null;
                return world.SmithInReach(me.Value);
            }
        }

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
        }

        private void Update()
        {
            if (IsOpen && InReach == null) { _forge = null; SetOpen(false); }
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (_scenes == null) _scenes = FindAnyObjectByType<TextScenePlayer>();
            if (_scenes != null && _scenes.Playing != null) return;
            if (_forge != null)
            {
                if (IsOpen && !_forgeScripted)
                {
                    var held = keyboard.spaceKey.isPressed || (Mouse.current != null && Mouse.current.leftButton.isPressed);
                    StepForge(Mathf.RoundToInt(Time.unscaledDeltaTime * 1000f), held, scripted: false);
                }
                if (IsOpen && keyboard.escapeKey.wasPressedThisFrame) { if (_forge.CanCancel) CancelForge(); else if (_forge.Finished) _forge = null; }
            }
            else if (keyboard.eKey.wasPressedThisFrame && (IsOpen || InReach != null)) SetOpen(!IsOpen);
            else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame) SetOpen(false);
            if (_runner != null && _runner.World != null && _runner.LocalPlayerId.HasValue)
                foreach (var e in _runner.FrameEvents.OfType<ItemCrafted>())
                    if (e.Player == _runner.LocalPlayerId)
                        _message = e.IsRuined ? "The piece is ruined. Half the materials are lost; the fee is kept." : $"You made {_runner.World.GearById(e.GearId)?.Name} ({_runner.World.GearById(e.GearId)?.Rarity}).";
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            if (!open) _forge = null;
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>Sends the craft command with a forge score.</summary>
        public void Craft(string recipeId, int score = NeutralScore)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestAction(me.Value, PlayerAction.Craft(recipeId, score));
        }

        /// <summary>Pays the smith to make a recipe at a set rarity (Common, Rare or Epic).</summary>
        public void Pay(string recipeId, Rarity rarity)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestAction(me.Value, PlayerAction.Smith(recipeId, rarity));
        }

        // --- The forge (ticket 146) ---------------------------------------------------------------

        private ForgePlan PlanFor(GearRecipeDefinition recipe)
        {
            var rarity = _runner.World.GearById(recipe.OutputGearId)?.Rarity ?? Rarity.Common;
            var tuning = _runner.Content != null ? _runner.Content.ForgeTuning : null;
            return tuning != null ? tuning.PlanFor(rarity) : DefaultPlanFor(rarity);
        }

        /// <summary>The plan when the content has no tuning asset: the table's numbers.</summary>
        private static ForgePlan DefaultPlanFor(Rarity rarity) => rarity == Rarity.Legendary ? new ForgePlan { Strikes = 8, SecondHeat = true, PerfectMs = 35, GoodMs = 90 }
            : rarity == Rarity.Epic ? new ForgePlan { Strikes = 6, PerfectMs = 45, GoodMs = 110 } : new ForgePlan();

        /// <summary>Opens the forge for a recipe the hunter can afford. Nothing is spent until the run ends.</summary>
        public void StartForge(string recipeId)
        {
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            var recipe = world?.GearRecipeById(recipeId);
            if (recipe == null || !me.HasValue || _forge != null) return;
            _forgeRecipe = recipeId;
            _forgePieceName = world.GearById(recipe.OutputGearId)?.Name;
            _forgeSent = false;
            _forgeScripted = false;
            _forge = new ForgeSession(PlanFor(recipe));
        }

        /// <summary>Feeds the forge run time and the key (the screen does this itself each frame; a test calls it to script a run). Sends the craft when the run ends.</summary>
        public void StepForge(int deltaMs, bool held, bool scripted = true)
        {
            if (_forge == null) return;
            if (scripted) _forgeScripted = true;
            _forge.Update(deltaMs, held);
            if (_forge.Finished && !_forgeSent)
            {
                _forgeSent = true;
                Craft(_forgeRecipe, _forge.Score);
            }
        }

        public void CancelForge()
        {
            _forge?.Cancel();
            if (_forge != null && _forge.Cancelled) _forge = null; // nothing was spent
        }

        private static readonly Color Back = new Color(0.12f, 0.12f, 0.14f, 1f);

        private static void Bar(Rect rect, float fill01, Color colour)
        {
            var old = GUI.color;
            GUI.color = Back;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = colour;
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(fill01), rect.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void Tick(Rect bar, float at01, float width, Color colour)
        {
            var old = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(new Rect(bar.x + bar.width * at01 - width / 2f, bar.y - 4f, width, bar.height + 8f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void DrawForge(SimulationWorld world)
        {
            var plan = _forge.Plan;
            GUILayout.Label($"FORGE: {_forgePieceName}", _title);
            GUILayout.Label($"Stage {_forge.StageIndex + 1} of {_forge.StageCount}.  Hold or press Space or the left mouse button.", _label);
            var bar = GUILayoutUtility.GetRect(640f, 34f);
            if (_forge.Finished)
            {
                var score = _forge.Score;
                GUILayout.Label($"Score: {score}%", _big);
                GUILayout.Label(score < world.RuinScoreBelow
                    ? $"Ruined. Under {world.RuinScoreBelow}% the piece is lost: half the materials are gone, the rest and the fee stay with you."
                    : score >= 100 ? "A perfect forging: Epic and Legendary are twice as likely."
                    : score >= 50 ? $"A fair forging: Epic and Legendary are {100 + (score - 50) * 2}% as likely as usual."
                    : "A poor forging: Epic and Legendary are half as likely.", _label);
                GUILayout.Label(string.Join("   ", _forge.Grades.Select(g => g == ForgeGrade.Perfect ? "Perfect" : g == ForgeGrade.Good ? "Good" : "Miss")), _label);
                if (GUILayout.Button("Back to the smith", _button, GUILayout.Height(34))) _forge = null;
                return;
            }
            switch (_forge.Stage)
            {
                case ForgeStageKind.Heat:
                    Bar(bar, _forge.GlowPermille / 1000f, Color.Lerp(new Color(0.5f, 0.1f, 0.05f), new Color(1f, 0.85f, 0.3f), _forge.GlowPermille / 1000f));
                    Tick(bar, plan.HeatTargetPermille / 1000f, 6f, Color.white);
                    GUILayout.Label("Heat: hold to pump the bellows, let go when the glow is on the mark.", _label);
                    break;
                case ForgeStageKind.Strike:
                    Bar(bar, 0f, Color.gray);
                    Tick(bar, 0.5f, 6f, Color.white);
                    Tick(bar, _forge.SweepPermille / 1000f, 10f, new Color(1f, 0.6f, 0.2f));
                    GUILayout.Label("Strike: press as the marker crosses the middle.", _label);
                    break;
                default:
                    Bar(bar, _forge.QuenchPermille / 1000f, Color.Lerp(new Color(1f, 0.6f, 0.2f), new Color(0.3f, 0.5f, 0.9f), _forge.QuenchPermille / 1000f));
                    Tick(bar, plan.QuenchTargetPermille / 1000f, 6f, Color.white);
                    GUILayout.Label("Quench: press when the metal reaches the mark.", _label);
                    break;
            }
            var pop = _forge.PopGrade;
            if (pop.HasValue)
            {
                if (pop == ForgeGrade.Perfect) { var old = GUI.color; GUI.color = new Color(1f, 0.9f, 0.4f, 0.35f); GUI.DrawTexture(new Rect(0, 0, UiScale.Width, UiScale.Height), Texture2D.whiteTexture); GUI.color = old; } // sparks
                GUILayout.Label(pop == ForgeGrade.Perfect ? "PERFECT" : pop == ForgeGrade.Good ? "Good" : "Miss", _big);
            }
            var done = _forge.Grades.Count;
            GUILayout.Label($"Score so far: {(done == 0 ? 0 : _forge.Grades.Sum(g => ForgeRun.Points(g)) / done)}%", _label);
            GUI.enabled = _forge.CanCancel;
            if (GUILayout.Button("Cancel (nothing is spent)", _button, GUILayout.Height(30))) CancelForge();
            GUI.enabled = true;
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (!IsOpen) return;
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            var smith = InReach;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value) || smith == null) return;
            var state = world.GetPlayer(me.Value);
            EnsureStyles();

            GUILayout.BeginArea(new Rect(UiScale.Width / 2f - 360, UiScale.Height / 2f - 260, 720, 520), GUI.skin.box);
            if (_forge != null)
            {
                DrawForge(world);
                GUILayout.EndArea();
                return;
            }
            var odds = world.CraftOdds(me.Value, NeutralScore);
            GUILayout.Label(smith.Name.ToUpperInvariant(), _title);
            GUILayout.Label($"Crafts made: {state.CraftCount}.   Your odds now:  Common {odds[0] / 100}%   Rare {odds[1] / 100}%   Epic {odds[2] / 100}%   Legendary {odds[3] / 100}%.   Gold: {state.Gold}", _label);
            GUILayout.Label("Craft plays the forge: a better forging makes Epic and Legendary likelier. More crafts and more Luck tip the odds too.", _label);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(360));
            foreach (var recipe in world.RecipesAt(me.Value, smith))
            {
                var piece = world.GearById(recipe.OutputGearId);
                var needs = string.Join(", ", recipe.Materials.Select(m => $"{m.Count} {world.MaterialById(m.MaterialId)?.Name} ({world.MaterialCount(me.Value, m.MaterialId)})"));
                GUILayout.BeginHorizontal();
                ItemIcons.Layout(recipe.OutputGearId, 36f, ItemIcons.Frame(piece)); // ticket 152: what it makes
                GUILayout.Label($"{piece?.Name}  ({piece?.Slot})   needs {needs}, {recipe.Fee} gold", _label, GUILayout.Width(264));
                var haveMaterials = recipe.Materials.All(m => world.MaterialCount(me.Value, m.MaterialId) >= m.Count);
                GUI.enabled = state.Gold >= recipe.Fee && haveMaterials;
                if (GUILayout.Button("Craft", _button, GUILayout.Height(40), GUILayout.Width(56))) StartForge(recipe.Id);
                foreach (var rarity in SimulationWorld.SmithRarities) // or pay the smith for a set rarity, with no forge (ticket 131)
                {
                    var price = world.SmithPrice(recipe, rarity);
                    GUI.enabled = state.Gold >= price && haveMaterials;
                    if (GUILayout.Button($"Smith: {rarity}\n{price} gold", _button, GUILayout.Height(40), GUILayout.Width(92))) Pay(recipe.Id, rarity);
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.Label(_message, _label);
            GUILayout.Label("[E] or [Esc] to close", _label);
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _heading = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _big = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }
    }
}
