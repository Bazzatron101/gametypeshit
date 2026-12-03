using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// Gathering in the overworld (ticket 128): draws each spot as a small marker (green and tall when the local hunter can gather it,
    /// grey and flat when it is empty for them), says "Press E to gather" beside one, and sends the gather command. The simulation decides.
    /// The markers are placeholder shapes made in code, named with the AI suffix.
    /// </summary>
    public sealed class GatheringView : MonoBehaviour
    {
        private SimulationRunner _runner;
        private readonly Dictionary<string, Transform> _markers = new Dictionary<string, Transform>();
        private Material _full, _empty;
        private GUIStyle _style;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void Update()
        {
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            foreach (var spot in world.GatherSpots)
            {
                if (!_markers.TryGetValue(spot.Id, out var marker) || marker == null)
                {
                    marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
                    marker.name = $"Gather {spot.Id}_AI";
                    Destroy(marker.GetComponent<Collider>());
                    marker.SetParent(transform, false);
                    _markers[spot.Id] = marker;
                }
                var full = world.IsSpotFull(me.Value, spot);
                var ground = world.Ground.HeightAt(spot.Position);
                marker.position = new Vector3(spot.Position.X, ground + (full ? 0.6f : 0.1f), spot.Position.Z);
                marker.localScale = new Vector3(0.9f, full ? 0.6f : 0.1f, 0.9f);
                marker.GetComponent<Renderer>().sharedMaterial = full ? Full() : Empty();
                marker.gameObject.SetActive(world.InOverworld);
            }

            foreach (var vein in world.GateVeins()) // ore veins in a gate (ticket 129)
            {
                if (!_markers.TryGetValue(vein.Id, out var marker) || marker == null)
                {
                    marker = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    marker.name = $"Gather {vein.Id}_AI";
                    Destroy(marker.GetComponent<Collider>());
                    marker.SetParent(transform, false);
                    _markers[vein.Id] = marker;
                }
                var full = world.IsVeinFull(me.Value, vein.Id);
                marker.position = new Vector3(vein.Position.X, vein.Position.Y + (full ? 0.5f : 0.15f), vein.Position.Z);
                marker.localScale = new Vector3(0.9f, full ? 1f : 0.3f, 0.9f);
                marker.GetComponent<Renderer>().sharedMaterial = full ? Ore() : Empty();
                marker.gameObject.SetActive(true);
            }
            foreach (var pair in _markers) // a vein's marker is hidden outside its gate
                if (pair.Key.StartsWith("vein:") && pair.Value != null && !world.HasGate) pair.Value.gameObject.SetActive(false);

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                if (world.GatherSpotInReach(me.Value) != null) _runner.RequestAction(me.Value, PlayerAction.Gather());
                else if (world.VeinInReach(me.Value) != null) _runner.RequestAction(me.Value, PlayerAction.Mine());
            }
        }

        private Material _ore;
        private Material Ore() => _ore ??= Make(new Color(0.55f, 0.6f, 0.85f));

        private Material Full() => _full ??= Make(new Color(0.35f, 0.8f, 0.35f));
        private Material Empty() => _empty ??= Make(new Color(0.45f, 0.45f, 0.45f));

        private static Material Make(Color colour)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { name = "Gather_AI", color = colour };
            return material;
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            var vein = world.VeinInReach(me.Value);
            if (vein.HasValue)
            {
                _style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(0, UiScale.Height - 150, UiScale.Width, 24), world.IsVeinFull(me.Value, vein.Value.Id) ? "Press E to mine" : "Worked out. It refills in a day.", _style);
                return;
            }
            var spot = world.GatherSpotInReach(me.Value);
            if (spot == null) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var material = world.MaterialById(spot.MaterialId);
            var text = world.IsSpotFull(me.Value, spot) ? $"Press E to gather {material?.Name ?? spot.MaterialId}" : "Empty. It grows back in a day.";
            GUI.Label(new Rect(0, UiScale.Height - 150, UiScale.Width, 24), text, _style);
        }
    }
}
