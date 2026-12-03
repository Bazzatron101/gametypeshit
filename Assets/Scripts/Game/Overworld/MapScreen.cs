using System.Linq;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HunterSystem.Game
{
    /// <summary>
    /// The full-screen map (ticket 137): M opens it, out of gates only, Esc or M closes it. It shows only what the host's world has revealed
    /// (ticket 136); unrevealed ground is dark. The picture is painted once from the same ground the world uses (heights, sea level and roads),
    /// so map and ground agree, and it needs no bake. Pan by dragging, zoom with the wheel; opens on the player. One waypoint per player: click
    /// to set, click it again to clear; it also shows in the world with its distance. A per-player setting, kept in the player's own preferences.
    /// The colours are placeholders. Added by <see cref="OverworldScene"/>.
    /// </summary>
    public sealed class MapScreen : MonoBehaviour
    {
        private const int PictureWidth = 256;
        private const string WaypointKey = "hs-waypoint";

        private SimulationRunner _runner;
        private OverworldScene _scene;
        private ThirdPersonCamera _camera;
        private Texture2D _land, _fog;
        private GUIStyle _name, _small, _credit;
        private Vector2 _centre;       // world x, z at the middle of the screen
        private float _metresPerPixel;
        private Vector2? _waypoint;
        private bool _dragging;

        public bool IsOpen { get; private set; }

        /// <summary>The waypoint the local player has set, or null (for tests).</summary>
        public Vector2? Waypoint => _waypoint;

        private void Start()
        {
            _runner = FindAnyObjectByType<SimulationRunner>();
            _scene = GetComponent<OverworldScene>();
            _camera = FindAnyObjectByType<ThirdPersonCamera>();
            try
            {
                if (PlayerPrefs.HasKey(WaypointKey + "-x")) _waypoint = new Vector2(PlayerPrefs.GetFloat(WaypointKey + "-x"), PlayerPrefs.GetFloat(WaypointKey + "-z"));
            }
            catch { /* preferences unavailable: no waypoint kept */ }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var world = _runner != null ? _runner.World : null;
            if (keyboard == null || world == null) return;
            if (IsOpen && (world.HasGate || keyboard.escapeKey.wasPressedThisFrame || keyboard.mKey.wasPressedThisFrame)) SetOpen(false);
            else if (!IsOpen && keyboard.mKey.wasPressedThisFrame && !world.HasGate) SetOpen(true);
        }

        public void SetOpen(bool open)
        {
            if (open == IsOpen) return;
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (open && (world == null || !me.HasValue || !world.HasPlayer(me.Value) || world.HasGate || _scene == null || _scene.Overworld == null)) return;
            IsOpen = open;
            if (open)
            {
                var at = world.GetPlayer(me.Value).Position;
                _centre = new Vector2(at.X, at.Z);
                _metresPerPixel = Mathf.Max(1f, _scene.Overworld.TileSize * _scene.Overworld.TilesX / Mathf.Max(600f, UiScale.Height - 120f));
                BuildLand(world);
            }
            if (_camera == null) return;
            if (open) _camera.ReleaseCursorForMenu(this);
            else _camera.EndMenu(this, recapture: true);
        }

        /// <summary>Sets or clears the waypoint at a world point (the map's click).</summary>
        public void ToggleWaypoint(Vector2 world)
        {
            if (_waypoint.HasValue && (_waypoint.Value - world).magnitude < 12f * _metresPerPixel) _waypoint = null;
            else _waypoint = world;
            try
            {
                if (_waypoint.HasValue)
                {
                    PlayerPrefs.SetFloat(WaypointKey + "-x", _waypoint.Value.x);
                    PlayerPrefs.SetFloat(WaypointKey + "-z", _waypoint.Value.y);
                }
                else
                {
                    PlayerPrefs.DeleteKey(WaypointKey + "-x");
                    PlayerPrefs.DeleteKey(WaypointKey + "-z");
                }
            }
            catch { /* preferences unavailable: the waypoint lasts this session */ }
        }

        /// <summary>The land picture: sea, land shaded by height, roads, from the world's own ground.</summary>
        private void BuildLand(SimulationWorld world)
        {
            var overworld = _scene.Overworld;
            if (_land != null) return;
            var width = PictureWidth;
            var depth = Mathf.Max(1, Mathf.RoundToInt(width * overworld.TileSize * overworld.TilesZ / (overworld.TileSize * overworld.TilesX)));
            var sizeX = overworld.TileSize * overworld.TilesX;
            var sizeZ = overworld.TileSize * overworld.TilesZ;
            _land = new Texture2D(width, depth, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, name = "Map_AI" };
            var pixels = new Color32[width * depth];
            for (var z = 0; z < depth; z++)
            for (var x = 0; x < width; x++)
            {
                var wx = overworld.Origin.x + (x + 0.5f) / width * sizeX;
                var wz = overworld.Origin.y + (z + 0.5f) / depth * sizeZ;
                var h = world.Ground.HeightAt(new Vec3(wx, 0f, wz));
                pixels[z * width + x] = h <= overworld.SeaLevel ? new Color32(48, 92, 150, 255)
                    : Color32.Lerp(new Color32(96, 150, 84, 255), new Color32(214, 210, 200, 255), Mathf.Clamp01((h - overworld.SeaLevel) / 500f));
            }
            foreach (var road in overworld.Roads)
                for (var i = 1; i < road.points.Count; i++)
                    for (var t = 0f; t <= 1f; t += 0.02f)
                    {
                        var p = Vector3.Lerp(road.points[i - 1], road.points[i], t);
                        var px = Mathf.FloorToInt((p.x - overworld.Origin.x) / sizeX * width);
                        var pz = Mathf.FloorToInt((p.z - overworld.Origin.y) / sizeZ * depth);
                        if (px >= 0 && pz >= 0 && px < width && pz < depth) pixels[pz * width + px] = new Color32(180, 150, 100, 255);
                    }
            _land.SetPixels32(pixels);
            _land.Apply();
        }

        private void BuildFog(SimulationWorld world)
        {
            var (cx, cz) = world.MapCells;
            if (cx == 0) return;
            if (_fog == null || _fog.width != cx || _fog.height != cz)
                _fog = new Texture2D(cx, cz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "MapFog_AI" };
            var bits = world.RevealedBits();
            var pixels = new Color32[cx * cz];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = (bits[i >> 3] & (1 << (i & 7))) != 0 ? new Color32(0, 0, 0, 0) : new Color32(10, 10, 16, 235);
            _fog.SetPixels32(pixels);
            _fog.Apply();
        }

        private Vector2 ToScreen(float x, float z) => new Vector2(UiScale.Width / 2f + (x - _centre.x) / _metresPerPixel, UiScale.Height / 2f - (z - _centre.y) / _metresPerPixel);

        private Vector2 ToWorld(Vector2 screen) => new Vector2(_centre.x + (screen.x - UiScale.Width / 2f) * _metresPerPixel, _centre.y - (screen.y - UiScale.Height / 2f) * _metresPerPixel);

        private void OnGUI()
        {
            using var uiScale = UiScale.Begin(); // one scale for every screen (ticket 154)
            var world = _runner != null ? _runner.World : null;
            var me = _runner != null ? _runner.LocalPlayerId : null;
            if (world == null || !me.HasValue || !world.HasPlayer(me.Value)) return;
            _name ??= new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            _small ??= new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            DrawWaypointInWorld(world, me.Value);
            if (!IsOpen) return;

            var overworld = _scene.Overworld;
            var sizeX = overworld.TileSize * overworld.TilesX;
            var sizeZ = overworld.TileSize * overworld.TilesZ;
            BuildFog(world);

            var previous = GUI.color;
            GUI.color = new Color(0.04f, 0.04f, 0.06f, 1f);
            GUI.DrawTexture(new Rect(0, 0, UiScale.Width, UiScale.Height), Texture2D.whiteTexture);
            GUI.color = previous;

            var topLeft = ToScreen(overworld.Origin.x, overworld.Origin.y + sizeZ);
            var rect = new Rect(topLeft.x, topLeft.y, sizeX / _metresPerPixel, sizeZ / _metresPerPixel);
            if (_land != null) GUI.DrawTexture(rect, _land);
            if (_fog != null) GUI.DrawTexture(rect, _fog);

            foreach (var place in world.FoundPlaces)
            {
                var site = world.PlaceById(place);
                if (site == null) continue;
                var p = ToScreen(site.Position.X, site.Position.Z);
                GUI.Label(new Rect(p.x - 80, p.y - 8, 160, 18), site.Name, _small);
            }
            foreach (var site in overworld.Gates)
            {
                if (!world.IsGateFound(site.gateId)) continue; // hidden gates never show until found
                var p = ToScreen(site.entrance.x, site.entrance.z);
                var known = site.knownFromStart;
                GUI.color = known ? new Color(1f, 0.85f, 0.3f) : new Color(0.6f, 0.9f, 1f);
                GUI.DrawTexture(new Rect(p.x - 5, p.y - 5, 10, 10), Texture2D.whiteTexture);
                GUI.color = previous;
                var rank = world.GateRankOf(site.gateId);
                GUI.Label(new Rect(p.x - 70, p.y + 6, 140, 18), rank != null ? $"{world.GateNameOf(site.gateId)} ({rank})" : world.GateNameOf(site.gateId), _small);
            }
            foreach (var id in world.PlayerIds)
            {
                var player = world.GetPlayer(id);
                var p = ToScreen(player.Position.X, player.Position.Z);
                var mine = id == me.Value;
                GUI.color = mine ? Color.white : new Color(0.5f, 1f, 0.5f);
                var size = mine ? 12f : 8f;
                GUI.DrawTexture(new Rect(p.x - size / 2, p.y - size / 2, size, size), Texture2D.whiteTexture);
                GUI.color = previous;
            }
            if (_waypoint.HasValue)
            {
                var p = ToScreen(_waypoint.Value.x, _waypoint.Value.y);
                GUI.color = new Color(1f, 0.3f, 0.3f);
                GUI.DrawTexture(new Rect(p.x - 6, p.y - 6, 12, 12), Texture2D.whiteTexture);
                GUI.color = previous;
            }
            GUI.Label(new Rect(16, 12, 600, 22), "MAP   drag to pan, wheel to zoom, click to set or clear your waypoint   [M] or [Esc] to close", _name);
            GUI.Label(new Rect(UiScale.Width - 236, UiScale.Height - 26, 220, 18), GameCredits.MapLine, _credit ??= new GUIStyle(_small) { alignment = TextAnchor.MiddleRight }); // ticket 149: the map's data credit

            var e = Event.current;
            if (e.type == EventType.ScrollWheel)
            {
                _metresPerPixel = Mathf.Clamp(_metresPerPixel * (1f + e.delta.y * 0.08f), 1f, 40f);
                e.Use();
            }
            else if (e.type == EventType.MouseDown && e.button == 0) { _dragging = false; _downAt = e.mousePosition; }
            else if (e.type == EventType.MouseDrag && e.button == 0)
            {
                if ((e.mousePosition - _downAt).magnitude > 4f) _dragging = true;
                if (_dragging) _centre += new Vector2(-e.delta.x, e.delta.y) * _metresPerPixel;
            }
            else if (e.type == EventType.MouseUp && e.button == 0 && !_dragging) ToggleWaypoint(ToWorld(e.mousePosition));
        }

        private Vector2 _downAt;

        /// <summary>The waypoint in the world: a marker over where it is, with the distance (ticket 137).</summary>
        private void DrawWaypointInWorld(SimulationWorld world, PlayerId me)
        {
            if (!_waypoint.HasValue || IsOpen) return;
            var camera = Camera.main;
            if (camera == null) return;
            var at = world.GetPlayer(me).Position;
            var ground = new Vector3(_waypoint.Value.x, world.Ground.HeightAt(new Vec3(_waypoint.Value.x, 0f, _waypoint.Value.y)) + 3f, _waypoint.Value.y);
            var screen = camera.WorldToScreenPoint(ground);
            if (screen.z <= 0f) return;
            var distance = (new Vector2(at.X, at.Z) - _waypoint.Value).magnitude;
            var previous = GUI.color;
            GUI.color = new Color(1f, 0.3f, 0.3f);
            var spot = UiScale.FromScreen(screen); // the camera's pixels in the scaled space (ticket 154)
            GUI.DrawTexture(new Rect(spot.x - 6, spot.y - 6, 12, 12), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(spot.x - 60, spot.y + 8, 120, 18), $"{distance:0} m", _small);
        }
    }
}
