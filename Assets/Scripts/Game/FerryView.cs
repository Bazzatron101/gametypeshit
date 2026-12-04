using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The ferries on screen (ticket 125): a placeholder dock at each end (a pier and a post, named "_AI"), and beside one a prompt to board. E marks you ready;
    /// the ferry sails when the whole party is waiting at the same dock, and says who is still to come. It says plainly when it is not sailing yet.
    /// </summary>
    public sealed class FerryView : MonoBehaviour
    {
        private SimulationRunner _runner;
        private readonly Dictionary<string, GameObject[]> _docks = new Dictionary<string, GameObject[]>();
        private GUIStyle _prompt;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private static GameObject Dock(string name, Vec3 at)
        {
            var root = new GameObject(name + "_AI");
            root.transform.position = new Vector3(at.X, at.Y, at.Z);
            void Part(PrimitiveType shape, Vector3 position, Vector3 scale, Color colour)
            {
                var part = GameObject.CreatePrimitive(shape);
                Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = position;
                part.transform.localScale = scale;
                part.GetComponent<Renderer>().material.color = colour;
            }
            Part(PrimitiveType.Cube, new Vector3(0f, 0.15f, 0f), new Vector3(2.4f, 0.3f, 7f), new Color(0.45f, 0.32f, 0.2f)); // the pier
            Part(PrimitiveType.Cylinder, new Vector3(1.1f, 1.2f, -3f), new Vector3(0.25f, 1.2f, 0.25f), new Color(0.3f, 0.22f, 0.14f)); // a post
            Part(PrimitiveType.Cube, new Vector3(1.1f, 2.5f, -3f), new Vector3(1.2f, 0.7f, 0.1f), new Color(0.85f, 0.8f, 0.6f)); // a sign
            return root;
        }

        private void Update()
        {
            var world = _runner != null ? _runner.World : null;
            if (world == null) return;
            foreach (var ferry in world.Ferries)
            {
                if (_docks.ContainsKey(ferry.Id)) continue;
                _docks[ferry.Id] = new[] { Dock($"Dock {ferry.PortName}", ferry.Port), Dock($"Dock {ferry.HarbourName}", ferry.Harbour) };
            }
            var me = _runner.LocalPlayerId;
            if (!me.HasValue || !world.HasPlayer(me.Value)) return;
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys == null || !keys.eKey.wasPressedThisFrame) return;
            var here = Here(world, me.Value);
            if (here != null && world.IsFerryOpen(here)) _runner.RequestAction(me.Value, PlayerAction.Ferry(here.Id));
        }

        private static FerryDefinition Here(SimulationWorld world, PlayerId me)
        {
            foreach (var ferry in world.Ferries) if (world.FerryEndAt(me, ferry) != 0) return ferry;
            return null;
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin();
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            var ferry = Here(world, me.Value);
            if (ferry == null) return;
            _prompt ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var end = world.FerryEndAt(me.Value, ferry);
            var to = end == 1 ? ferry.HarbourName : ferry.PortName;
            string text;
            if (!world.IsFerryOpen(ferry)) text = $"The ferry to {to} is not sailing yet.";
            else if (world.FerryWaitingFor(me.Value) == ferry.Id)
            {
                var (waiting, party) = world.FerryCounts(ferry.Id);
                text = $"Waiting for the party to board ({waiting} of {party}).  [E] to stay ashore";
            }
            else text = $"Press E to board the ferry to {to}";
            GUI.Label(new Rect(UiScale.Width / 2f - 320f, UiScale.Height * 0.62f, 640f, 30f), text, _prompt);
        }
    }
}
