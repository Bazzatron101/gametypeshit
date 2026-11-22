using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Draws the sickness on the ground (ticket 96): a flat disc, pale and thin while it is only the warning mark, sickly green once it hurts.
    /// Placeholder shapes made in code and named with the AI suffix.
    /// </summary>
    public sealed class HazardView : MonoBehaviour
    {
        private SimulationRunner _runner;
        private readonly Dictionary<int, Transform> _discs = new Dictionary<int, Transform>();
        private Material _warn, _harm;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void LateUpdate()
        {
            var world = _runner != null ? _runner.World : null;
            if (world == null) return;
            var live = new HashSet<int>();
            foreach (var hazard in world.Hazards)
            {
                live.Add(hazard.Id);
                if (!_discs.TryGetValue(hazard.Id, out var disc) || disc == null)
                {
                    disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
                    disc.name = $"Hazard {hazard.Id}_AI";
                    Destroy(disc.GetComponent<Collider>());
                    disc.SetParent(transform, false);
                    _discs[hazard.Id] = disc;
                }
                disc.position = new Vector3(hazard.Position.X, hazard.Position.Y + 0.04f, hazard.Position.Z);
                disc.localScale = new Vector3(hazard.Radius * 2f, hazard.IsHarmful ? 0.04f : 0.015f, hazard.Radius * 2f);
                disc.GetComponent<Renderer>().sharedMaterial = hazard.IsHarmful ? Harm() : Warn();
            }
            var gone = new List<int>();
            foreach (var pair in _discs) if (!live.Contains(pair.Key)) gone.Add(pair.Key);
            foreach (var id in gone)
            {
                if (_discs[id] != null) Destroy(_discs[id].gameObject);
                _discs.Remove(id);
            }
        }

        private Material Warn() => _warn ??= Make(new Color(0.85f, 0.85f, 0.5f));
        private Material Harm() => _harm ??= Make(new Color(0.4f, 0.55f, 0.2f));

        private static Material Make(Color colour) =>
            new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")) { name = "Hazard_AI", color = colour };
    }
}
