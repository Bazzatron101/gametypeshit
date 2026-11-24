using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// The smith's screen (ticket 130): walk up and press E. The smith's recipes and any you have found: what each makes, what it needs and what
    /// you hold, and the odds of each rarity for your next craft. Craft sends a forge score of 50 (neutral) until the forge minigame (ticket 146)
    /// supplies a real one. Crafting is a command, so the host decides.
    /// </summary>
    public sealed class CraftingPanel : MonoBehaviour
    {
        /// <summary>The score Craft sends until the forge minigame lands.</summary>
        public const int NeutralScore = 50;

        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private TextScenePlayer _scenes;
        private GUIStyle _title, _label, _button, _heading;
        private Vector2 _scroll;
        private string _message = "";

        public bool IsOpen { get; private set; }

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
            if (IsOpen && InReach == null) SetOpen(false);
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (_scenes == null) _scenes = FindAnyObjectByType<TextScenePlayer>();
            if (_scenes != null && _scenes.Playing != null) return;
            if (keyboard.eKey.wasPressedThisFrame && (IsOpen || InReach != null)) SetOpen(!IsOpen);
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
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>Pays the smith to make a recipe at a set rarity (Common, Rare or Epic).</summary>
        public void Pay(string recipeId, Rarity rarity)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestSale(me.Value, SimulationWorld.SmithCommand(recipeId, rarity));
        }

        /// <summary>Crafts a recipe with a forge score.</summary>
        public void Craft(string recipeId, int score = NeutralScore)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestSale(me.Value, $"craft:{recipeId}:{score}");
        }

        private void OnGUI()
        {
            if (!IsOpen) return;
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            var smith = InReach;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value) || smith == null) return;
            var state = world.GetPlayer(me.Value);
            EnsureStyles();
            var odds = world.CraftOdds(me.Value, NeutralScore);

            GUILayout.BeginArea(new Rect(Screen.width / 2f - 360, Screen.height / 2f - 260, 720, 520), GUI.skin.box);
            GUILayout.Label(smith.Name.ToUpperInvariant(), _title);
            GUILayout.Label($"Crafts made: {state.CraftCount}.   Your odds now:  Common {odds[0] / 100}%   Rare {odds[1] / 100}%   Epic {odds[2] / 100}%   Legendary {odds[3] / 100}%.   Gold: {state.Gold}", _label);
            GUILayout.Label("More crafts and more Luck tip the odds toward the rarer tiers.", _label);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(360));
            foreach (var recipe in world.RecipesAt(me.Value, smith))
            {
                var piece = world.GearById(recipe.OutputGearId);
                var needs = string.Join(", ", recipe.Materials.Select(m => $"{m.Count} {world.MaterialById(m.MaterialId)?.Name} ({world.MaterialCount(me.Value, m.MaterialId)})"));
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{piece?.Name}  ({piece?.Slot})   needs {needs}, {recipe.Fee} gold", _label, GUILayout.Width(300));
                var haveMaterials = recipe.Materials.All(m => world.MaterialCount(me.Value, m.MaterialId) >= m.Count);
                GUI.enabled = state.Gold >= recipe.Fee && haveMaterials;
                if (GUILayout.Button("Craft", _button, GUILayout.Height(40), GUILayout.Width(56))) Craft(recipe.Id);
                foreach (var rarity in SimulationWorld.SmithRarities) // or pay the smith for a set rarity (ticket 131)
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
            _button = new GUIStyle(GUI.skin.button) { fontSize = 13 };
        }
    }
}
