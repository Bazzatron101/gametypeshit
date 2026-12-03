using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// Recipe pages in the overworld (ticket 145): each is drawn as a small standing slab (bright for a hunter who has not read it, grey for one who has),
    /// with "Press E to read" beside it. Reading is a command, so the host decides. The slabs are placeholder shapes made in code, named with the AI suffix.
    /// </summary>
    public sealed class RecipePageView : MonoBehaviour
    {
        private SimulationRunner _runner;
        private readonly Dictionary<string, Transform> _slabs = new Dictionary<string, Transform>();
        private Material _unread, _read;
        private GUIStyle _style;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void Update()
        {
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            foreach (var page in world.RecipePages)
            {
                if (!_slabs.TryGetValue(page.Id, out var slab) || slab == null)
                {
                    slab = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    slab.name = $"Recipe page {page.Id}_AI";
                    Destroy(slab.GetComponent<Collider>());
                    slab.SetParent(transform, false);
                    _slabs[page.Id] = slab;
                }
                var read = world.HasReadPage(me.Value, page);
                slab.position = new Vector3(page.Position.X, world.Ground.HeightAt(page.Position) + 0.8f, page.Position.Z);
                slab.localScale = new Vector3(0.7f, 1.6f, 0.12f);
                slab.GetComponent<Renderer>().sharedMaterial = read ? Read() : Unread();
                slab.gameObject.SetActive(world.InOverworld);
            }
            var keyboard = Keyboard.current;
            var near = world.RecipePageInReach(me.Value);
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame && near != null) _runner.RequestAction(me.Value, PlayerAction.ReadPage(near.Id));
        }

        private Material Unread() => _unread ??= Make(new Color(0.95f, 0.85f, 0.4f));
        private Material Read() => _read ??= Make(new Color(0.45f, 0.45f, 0.45f));

        private static Material Make(Color colour)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new Material(shader) { name = "RecipePage_AI", color = colour };
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            var page = world.RecipePageInReach(me.Value);
            if (page == null) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var name = page.GearRecipeId != null ? world.GearById(world.GearRecipeById(page.GearRecipeId)?.OutputGearId)?.Name + " (a smith's recipe)" : world.RecipeById(page.MealRecipeId)?.Name + " (a meal)";
            GUI.Label(new Rect(0, UiScale.Height - 180, UiScale.Width, 24), world.HasReadPage(me.Value, page) ? $"You know the recipe for {name}." : $"Press E to read the page: {name}", _style);
        }
    }
}
