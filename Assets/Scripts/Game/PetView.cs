using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Draws every hunter's pet out (ticket 157), following a little behind them and hidden while they ride, and the wild pets standing in
    /// the overworld. Near a wild pet the local hunter sees "Press E to offer it its food" and E sends <see cref="PlayerAction.Tame"/>.
    /// </summary>
    public sealed class PetView : MonoBehaviour
    {
        private SimulationRunner _runner;
        private readonly Dictionary<PlayerId, (string pet, GameObject view)> _following = new Dictionary<PlayerId, (string, GameObject)>();
        private readonly Dictionary<string, GameObject> _wild = new Dictionary<string, GameObject>();
        private GUIStyle _prompt;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void Update()
        {
            var world = _runner != null ? _runner.World : null;
            if (world == null) return;
            var seen = new HashSet<PlayerId>();
            foreach (var id in world.PlayerIds)
            {
                var state = world.GetPlayer(id);
                var pet = state.PetOut;
                if (pet == null) continue;
                seen.Add(id);
                if (!_following.TryGetValue(id, out var have) || have.view == null || have.pet != pet.Definition.Id)
                {
                    if (have.view != null) Destroy(have.view);
                    have = (pet.Definition.Id, PetLooks.Build(pet.Definition.Id, false));
                    _following[id] = have;
                }
                var hunter = _runner.GetRenderPosition(id);
                var behind = hunter - new Vector3(state.Facing.X, 0f, state.Facing.Z).normalized * 1.4f + Vector3.right * 0.6f;
                var target = new Vector3(behind.x, hunter.y, behind.z);
                have.view.SetActive(!state.IsMounted && !state.IsDefeated);
                have.view.transform.position = Vector3.Lerp(have.view.transform.position, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
                var look = hunter - have.view.transform.position; look.y = 0f;
                if (look.sqrMagnitude > 0.01f) have.view.transform.rotation = Quaternion.LookRotation(look);
            }
            var gone = new List<PlayerId>();
            foreach (var pair in _following) if (!seen.Contains(pair.Key)) gone.Add(pair.Key);
            foreach (var id in gone) { if (_following[id].view != null) Destroy(_following[id].view); _following.Remove(id); }

            foreach (var wild in world.WildPets)
            {
                if (!_wild.TryGetValue(wild.Id, out var view) || view == null)
                {
                    view = PetLooks.Build(wild.PetId, true);
                    view.transform.position = new Vector3(wild.Position.X, wild.Position.Y, wild.Position.Z);
                    _wild[wild.Id] = view;
                }
            }

            var me = _runner.LocalPlayerId;
            if (me.HasValue && world.HasPlayer(me.Value) && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame)
            {
                var near = world.WildPetInReach(me.Value);
                if (near != null && !world.HasPet(me.Value, near.PetId)) _runner.RequestAction(me.Value, PlayerAction.Tame(near.Id));
            }
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin();
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            var near = world.WildPetInReach(me.Value);
            if (near == null) return;
            _prompt ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var definition = world.PetDefinitionOf(near.PetId);
            var text = world.HasPet(me.Value, near.PetId) ? (definition?.Name ?? near.PetId) + " is yours"
                : $"Press E to offer the {definition?.Name ?? near.PetId} some {world.PetFoodName(near.PetId)}";
            GUI.Label(new Rect(UiScale.Width / 2f - 300f, UiScale.Height * 0.72f, 600f, 30f), text, _prompt);
        }
    }
}
