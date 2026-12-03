using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// The inn kitchen's screen (ticket 134): walk up and press E. Known recipes with what each needs, what you hold, the servings and the
    /// buff a meal would have if cooked now (your cooking experience raises it); the keeper's recipes for sale. Cooking and learning are commands.
    /// </summary>
    public sealed class CookingPanel : MonoBehaviour
    {
        private SimulationRunner _runner;
        private ThirdPersonCamera _camera;
        private TextScenePlayer _scenes;
        private GUIStyle _title, _label, _button, _heading;
        private Vector2 _scroll;

        public bool IsOpen { get; private set; }

        public KitchenDefinition InReach
        {
            get
            {
                var world = _runner != null ? _runner.World : null;
                var me = _runner != null ? _runner.LocalPlayerId : null;
                if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return null;
                return world.KitchenInReach(me.Value);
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
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            IsOpen = open;
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>Cooks a recipe, or learns one the keeper sells.</summary>
        public void Cook(string recipeId) => Send(PlayerAction.Cook(recipeId));
        public void Learn(string recipeId) => Send(PlayerAction.LearnRecipe(recipeId));

        private void Send(PlayerAction action)
        {
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (me.HasValue) _runner.RequestAction(me.Value, action);
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            if (!IsOpen) return;
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            var kitchen = InReach;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value) || kitchen == null) return;
            var state = world.GetPlayer(me.Value);
            EnsureStyles();
            var bonus = SimulationWorld.CookingBonusPercent(state.MealsCooked);

            GUILayout.BeginArea(new Rect(UiScale.Width / 2f - 340, UiScale.Height / 2f - 250, 680, 500), GUI.skin.box);
            GUILayout.Label(kitchen.Name.ToUpperInvariant(), _title);
            GUILayout.Label($"Meals cooked: {state.MealsCooked}.  Your cooking adds +{bonus}% to a meal's buff (+10% at 25, +20% at 50, +30% at 100).   Gold: {state.Gold}", _label);
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(400));
            GUILayout.Label("Recipes you know", _heading);
            foreach (var recipe in world.MealRecipes.Where(r => world.KnowsRecipe(me.Value, r.Id)))
            {
                var needs = string.Join(", ", recipe.Ingredients.Select(i => $"{i.Count} {world.MaterialById(i.MaterialId)?.Name} ({world.MaterialCount(me.Value, i.MaterialId)})"));
                var buff = string.Join(", ", recipe.Buff.Select(b => $"+{(b.Amount * (100 + bonus) + 50) / 100} {b.Stat}"));
                GUILayout.BeginHorizontal();
                ItemIcons.Layout(recipe.Id, 36f); // ticket 152
                GUILayout.Label($"{recipe.Name}: {recipe.Servings} servings, {buff}\n   needs {needs}", _label, GUILayout.Width(460));
                GUI.enabled = world.CanCook(me.Value, recipe.Id);
                if (GUILayout.Button("Cook", _button, GUILayout.Height(40))) Cook(recipe.Id);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
            var forSale = kitchen.RecipesForSale.Select(world.RecipeById).Where(r => r != null && !world.KnowsRecipe(me.Value, r.Id)).ToList();
            if (forSale.Count > 0)
            {
                GUILayout.Label("The keeper teaches", _heading);
                foreach (var recipe in forSale)
                {
                    GUILayout.BeginHorizontal();
                    ItemIcons.Layout(recipe.Id, 28f);
                    GUILayout.Label($"{recipe.Name}: {string.Join(", ", recipe.Buff.Select(b => $"+{b.Amount} {b.Stat}"))}", _label, GUILayout.Width(468));
                    GUI.enabled = state.Gold >= recipe.Price;
                    if (GUILayout.Button($"Learn for {recipe.Price} gold", _button)) Learn(recipe.Id);
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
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
