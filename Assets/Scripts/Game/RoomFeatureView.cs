using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// Draws a gate's room features (ticket 76) as placeholder shapes made in code, named with the AI suffix: pillars, floor traps that change
    /// colour from rest to warning to hurting, chests (dark for a hunter who has opened them), ledges and stairs. Also says "Press E to open"
    /// at a chest and sends the open command. The simulation decides everything.
    /// </summary>
    public sealed class RoomFeatureView : MonoBehaviour
    {
        private SimulationRunner _runner;
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly Dictionary<(int room, int index), Renderer> _traps = new Dictionary<(int, int), Renderer>();
        private readonly Dictionary<(int room, int index), Renderer> _chests = new Dictionary<(int, int), Renderer>();
        private object _builtFor;
        private int _builtFloor = -1;
        private Material _stone, _rest, _warn, _armed, _chest, _chestOpen, _raised;
        private GUIStyle _style;

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private static Material Make(string name, Color colour)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return new Material(shader) { name = name + "_AI", color = colour };
        }

        private void Materials()
        {
            if (_stone != null) return;
            _stone = Make("Feature_Stone", new Color(0.45f, 0.45f, 0.5f));
            _rest = Make("Feature_TrapRest", new Color(0.3f, 0.28f, 0.28f));
            _warn = Make("Feature_TrapWarn", new Color(1f, 0.7f, 0.2f));
            _armed = Make("Feature_TrapArmed", new Color(0.9f, 0.15f, 0.1f));
            _chest = Make("Feature_Chest", new Color(0.7f, 0.5f, 0.2f));
            _chestOpen = Make("Feature_ChestOpened", new Color(0.3f, 0.25f, 0.15f));
            _raised = Make("Feature_Raised", new Color(0.55f, 0.5f, 0.42f));
        }

        private GameObject Piece(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name + "_AI";
            Destroy(go.GetComponent<Collider>()); // the simulation owns collision
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            _made.Add(go);
            return go;
        }

        private void Clear()
        {
            foreach (var go in _made) if (go != null) Destroy(go);
            _made.Clear();
            _traps.Clear();
            _chests.Clear();
            _builtFor = null;
            _builtFloor = -1;
        }

        private void Build(SimulationWorld world)
        {
            Materials();
            Dress(world);
            foreach (var placed in world.Gate.Layout.Features)
            {
                var f = placed.Feature;
                var at = placed.Position;
                var name = $"{f.Kind} {placed.Room}.{placed.Index}";
                switch (f.Kind)
                {
                    case RoomFeatureKind.Cover:
                        Piece(PrimitiveType.Cylinder, name, new Vector3(at.X, 1.2f, at.Z), new Vector3(f.Radius * 2f, 1.2f, f.Radius * 2f), _stone);
                        break;
                    case RoomFeatureKind.Trap:
                        _traps[(placed.Room, placed.Index)] = Piece(PrimitiveType.Cylinder, name, new Vector3(at.X, 0.03f, at.Z), new Vector3(f.Radius * 2f, 0.03f, f.Radius * 2f), _rest).GetComponent<Renderer>();
                        break;
                    case RoomFeatureKind.Chest:
                        _chests[(placed.Room, placed.Index)] = Piece(PrimitiveType.Cube, name, new Vector3(at.X, 0.35f, at.Z), new Vector3(0.9f, 0.7f, 0.6f), _chest).GetComponent<Renderer>();
                        break;
                    case RoomFeatureKind.Ledge:
                        Piece(PrimitiveType.Cube, name, new Vector3((placed.Rect.MinX + placed.Rect.MaxX) / 2f, f.Height / 2f, (placed.Rect.MinZ + placed.Rect.MaxZ) / 2f),
                            new Vector3(placed.Rect.MaxX - placed.Rect.MinX, f.Height, placed.Rect.MaxZ - placed.Rect.MinZ), _raised);
                        break;
                    case RoomFeatureKind.Stairs:
                        BuildStairs(placed, name);
                        break;
                }
            }
        }

        /// <summary>Stairs as a run of low boxes, each a step as high as the ground model says the stairs are at its middle.</summary>
        private void BuildStairs(PlacedFeature placed, string name)
        {
            var f = placed.Feature;
            var steps = Mathf.Max(2, Mathf.CeilToInt(f.Height / 0.25f));
            var rise = new GroundRise(placed.Rect, f.Height, placed.Toward);
            var alongZ = placed.Toward == RoomSide.North || placed.Toward == RoomSide.South;
            var length = alongZ ? placed.Rect.MaxZ - placed.Rect.MinZ : placed.Rect.MaxX - placed.Rect.MinX;
            var across = alongZ ? placed.Rect.MaxX - placed.Rect.MinX : placed.Rect.MaxZ - placed.Rect.MinZ;
            for (var i = 0; i < steps; i++)
            {
                var t = (i + 0.5f) / steps; // how far up the run
                var sign = placed.Toward == RoomSide.North || placed.Toward == RoomSide.East ? 1f : -1f;
                var centre = new Vec3((placed.Rect.MinX + placed.Rect.MaxX) / 2f, 0f, (placed.Rect.MinZ + placed.Rect.MaxZ) / 2f);
                var offset = (t - 0.5f) * length * sign;
                var x = centre.X + (alongZ ? 0f : offset);
                var z = centre.Z + (alongZ ? offset : 0f);
                var height = Mathf.Max(0.05f, rise.HeightAt(new Vec3(x, 0f, z)));
                Piece(PrimitiveType.Cube, name + $" step {i}", new Vector3(x, height / 2f, z), new Vector3(alongZ ? across : length / steps, height, alongZ ? length / steps : across), _raised);
            }
        }

        /// <summary>The gate's theme kit colours for the features (ticket 77), or the plain ones.</summary>
        private void Dress(SimulationWorld world)
        {
            var kit = _runner.Content != null ? _runner.Content.ThemeKitById(world.Gate.Definition.ThemeId) : null;
            _stone.color = kit != null ? kit.Cover : new Color(0.45f, 0.45f, 0.5f);
            _raised.color = kit != null ? kit.Raised : new Color(0.55f, 0.5f, 0.42f);
            _chest.color = kit != null ? kit.Chest : new Color(0.7f, 0.5f, 0.2f);
        }

        private void Update()
        {
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !world.HasGate)
            {
                if (_made.Count > 0 || _builtFor != null) Clear();
                return;
            }
            var key = world.Gate.Layout;
            if (!ReferenceEquals(_builtFor, key))
            {
                Clear();
                _builtFor = key;
                Build(world);
            }
            foreach (var trap in world.Traps())
                if (_traps.TryGetValue((trap.Room, trap.Index), out var renderer))
                    renderer.sharedMaterial = trap.Phase == TrapPhase.Armed ? _armed : trap.Phase == TrapPhase.Warning ? _warn : _rest;
            if (!me.HasValue || !world.HasPlayer(me.Value)) return;
            foreach (var pair in _chests)
                pair.Value.sharedMaterial = world.HasOpenedChest(me.Value, pair.Key.room, pair.Key.index) ? _chestOpen : _chest;
            var near = world.ChestInReach(me.Value);
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame && near != null && !world.HasOpenedChest(me.Value, near.Room, near.Index))
                _runner.RequestAction(me.Value, PlayerAction.OpenChest(near.Room, near.Index));
        }

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !world.HasGate || !me.HasValue || !world.HasPlayer(me.Value)) return;
            var chest = world.ChestInReach(me.Value);
            if (chest == null) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(0, UiScale.Height - 150, UiScale.Width, 24), world.HasOpenedChest(me.Value, chest.Room, chest.Index) ? "You have opened this chest." : "Press E to open the chest", _style);
        }
    }
}
