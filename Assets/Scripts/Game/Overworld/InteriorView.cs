using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace HunterSystem.Game
{
    /// <summary>
    /// The insides of buildings (ticket 172), drawn round the camera. While the local hunter or the camera is inside a building its roof is hidden
    /// and its walls cut down to a low height, so the camera sees in (third and first person) and never looks at a wall from inside it. The
    /// furniture each inside's plan lays out is drawn instanced per kind, only within a short distance (shorter on lower graphics levels). Each
    /// door swings open as anyone comes near it. At night the nearest buildings' lights come on.
    /// </summary>
    public sealed class InteriorView
    {
        private const float ChunkSize = 32f;
        private const int MaxPerCall = 1023;

        private readonly EnvironmentAsset _environment;
        private readonly List<EnvironmentView.EnterableBuilding> _buildings;
        private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();
        private readonly HashSet<int> _cut = new HashSet<int>();
        private readonly HashSet<int> _nowCut = new HashSet<int>();
        private readonly float[] _doorOpen;
        private readonly Dictionary<string, (Mesh mesh, RenderParams[] parts)> _kinds = new Dictionary<string, (Mesh, RenderParams[])>();
        private readonly Dictionary<long, Dictionary<string, List<Matrix4x4>>> _furniture = new Dictionary<long, Dictionary<string, List<Matrix4x4>>>();
        private readonly Dictionary<Material, List<Matrix4x4>> _doors = new Dictionary<Material, List<Matrix4x4>>();
        private readonly List<Light> _lights = new List<Light>();
        private readonly Mesh _doorMesh;

        public InteriorView(EnvironmentAsset environment, OverworldAsset overworld, List<EnvironmentView.EnterableBuilding> buildings, Transform parent)
        {
            _environment = environment;
            _buildings = buildings ?? new List<EnvironmentView.EnterableBuilding>();
            _doorOpen = new float[_buildings.Count];
            foreach (var kind in environment != null ? environment.interiors : new EnvironmentAsset.InteriorKind[0])
            {
                if (kind?.mesh == null || kind.materials == null) continue;
                var count = Mathf.Min(kind.mesh.subMeshCount, kind.materials.Length);
                var parts = new RenderParams[count];
                var ok = true;
                for (var i = 0; i < count; i++)
                {
                    if (kind.materials[i] == null || !kind.materials[i].enableInstancing) { ok = false; break; }
                    parts[i] = new RenderParams(kind.materials[i]) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
                }
                if (ok) _kinds[kind.id] = (kind.mesh, parts);
            }
            var trades = new Dictionary<string, SettlementTrade>();
            if (overworld != null) foreach (var s in overworld.Settlements) if (s != null && s.label != null) trades[s.label] = s.trade;
            for (var i = 0; i < _buildings.Count; i++)
            {
                var b = _buildings[i];
                if (_doorMesh == null && b.Kind.door != null) _doorMesh = b.Kind.door;
                // Where it is, for finding the building a hunter is in.
                var reach = b.Data.footprint.magnitude / 2f;
                for (var cz = Cell(b.Data.position.z - reach); cz <= Cell(b.Data.position.z + reach); cz++)
                for (var cx = Cell(b.Data.position.x - reach); cx <= Cell(b.Data.position.x + reach); cx++)
                {
                    var key = Key(cx, cz);
                    if (!_cells.TryGetValue(key, out var list)) _cells[key] = list = new List<int>();
                    list.Add(i);
                }
                // Its furniture, by chunk and kind.
                trades.TryGetValue(b.Data.settlement ?? "", out var trade);
                var plan = Interiors.PlanFor(b.Data.role, trade, b.Data.footprint, Interiors.IdOf(b.Data));
                var chunkKey = Key(Mathf.FloorToInt(b.Data.position.x / ChunkSize), Mathf.FloorToInt(b.Data.position.z / ChunkSize));
                if (!_furniture.TryGetValue(chunkKey, out var chunk)) _furniture[chunkKey] = chunk = new Dictionary<string, List<Matrix4x4>>();
                foreach (var piece in plan.Pieces)
                {
                    if (!chunk.TryGetValue(piece.Kind, out var matrices)) chunk[piece.Kind] = matrices = new List<Matrix4x4>();
                    matrices.Add(PieceMatrix(b.Data, piece));
                }
                PieceCount += plan.Pieces.Count;
            }
            for (var i = 0; i < 12; i++)
            {
                var go = new GameObject("Night light_AI");
                go.transform.SetParent(parent, false);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.shadows = LightShadows.None;
                light.enabled = false;
                _lights.Add(light);
            }
        }

        /// <summary>How many buildings can be walked into, and how many pieces of furniture they hold (tests).</summary>
        public int BuildingCount => _buildings.Count;
        public int PieceCount { get; }

        /// <summary>The buildings cut away now (their index in the overworld's buildings), for tests.</summary>
        public IEnumerable<int> CutAway
        {
            get { foreach (var i in _cut) yield return _buildings[i].Index; }
        }

        /// <summary>The roof of the enterable building at <paramref name="buildingIndex"/> in the overworld's buildings, or null (tests).</summary>
        public Renderer RoofOf(int buildingIndex)
        {
            foreach (var b in _buildings) if (b.Index == buildingIndex) return b.Roof;
            return null;
        }

        /// <summary>The lights lit now (tests).</summary>
        public int LitCount { get; private set; }

        public static Matrix4x4 PieceMatrix(OverworldAsset.BuildingData b, Interiors.Piece piece)
        {
            var at = Interiors.ToWorld(b, piece.Local);
            return Matrix4x4.TRS(new Vector3(at.x, b.position.y + 0.06f, at.y), Quaternion.Euler(0f, b.yaw + piece.Yaw, 0f), new Vector3(piece.Size.x, 1f, piece.Size.y));
        }

        /// <summary>
        /// The frame's work: cut away the buildings <paramref name="hunter"/> or <paramref name="eye"/> is in, draw the furniture and doors near
        /// <paramref name="eye"/>, open doors near anyone in <paramref name="people"/>, and light the nearest insides when <paramref name="night"/>.
        /// </summary>
        public void Draw(Vector3 eye, Vector3? hunter, IReadOnlyList<Vector3> people, bool night, int level)
        {
            if (_environment == null) return;
            _nowCut.Clear();
            var inside = BuildingAt(eye);
            if (inside >= 0) _nowCut.Add(inside);
            if (hunter.HasValue) { inside = BuildingAt(hunter.Value); if (inside >= 0) _nowCut.Add(inside); }
            foreach (var i in _cut) if (!_nowCut.Contains(i)) SetCut(i, false);
            foreach (var i in _nowCut) if (!_cut.Contains(i)) SetCut(i, true);
            _cut.Clear();
            foreach (var i in _nowCut) _cut.Add(i);

            var reach = EnvironmentAsset.ForLevel(_environment.interiorDistanceByLevel, level, 40f);
            var halfDiagonal = ChunkSize * 0.7072f;
            foreach (var pair in _furniture)
            {
                var cx = (int)(pair.Key >> 32);
                var cz = (int)(uint)pair.Key;
                var centre = new Vector2((cx + 0.5f) * ChunkSize, (cz + 0.5f) * ChunkSize);
                if (Vector2.Distance(new Vector2(eye.x, eye.z), centre) - halfDiagonal > reach) continue;
                foreach (var kind in pair.Value)
                {
                    if (!_kinds.TryGetValue(kind.Key, out var art)) continue;
                    for (var sub = 0; sub < art.parts.Length; sub++)
                        for (var start = 0; start < kind.Value.Count; start += MaxPerCall)
                            Graphics.RenderMeshInstanced(art.parts[sub], art.mesh, sub, kind.Value, Mathf.Min(MaxPerCall, kind.Value.Count - start), start);
                }
            }
            DrawDoors(eye, people, reach * 2f);
            LightInsides(eye, night, (int)EnvironmentAsset.ForLevel(System.Array.ConvertAll(_environment.nightLightsByLevel ?? new int[0], v => (float)v), level, 6f));
        }

        private void DrawDoors(Vector3 eye, IReadOnlyList<Vector3> people, float reach)
        {
            if (_doorMesh == null) return;
            foreach (var list in _doors.Values) list.Clear();
            for (var i = 0; i < _buildings.Count; i++)
            {
                var b = _buildings[i].Data;
                var hinge = Interiors.ToWorld(b, new Vector2(-0.8f, b.footprint.y / 2f - 0.15f));
                var hinge3 = new Vector3(hinge.x, b.position.y + 0.02f, hinge.y);
                if ((hinge3 - eye).sqrMagnitude > reach * reach) continue;
                var near = false;
                if (people != null) foreach (var p in people) if ((new Vector2(p.x, p.z) - hinge).sqrMagnitude < 9f) { near = true; break; }
                _doorOpen[i] = Mathf.MoveTowards(_doorOpen[i], near ? 1f : 0f, Time.deltaTime * 2.5f);
                var door = _buildings[i].Door;
                if (door == null || !door.enableInstancing) continue;
                if (!_doors.TryGetValue(door, out var matrices)) _doors[door] = matrices = new List<Matrix4x4>();
                matrices.Add(Matrix4x4.TRS(hinge3, Quaternion.Euler(0f, b.yaw + 100f * _doorOpen[i], 0f), Vector3.one));
            }
            foreach (var pair in _doors)
            {
                if (pair.Value.Count == 0) continue;
                var rp = new RenderParams(pair.Key) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true };
                for (var start = 0; start < pair.Value.Count; start += MaxPerCall)
                    Graphics.RenderMeshInstanced(rp, _doorMesh, 0, pair.Value, Mathf.Min(MaxPerCall, pair.Value.Count - start), start);
            }
        }

        /// <summary>The nearest insides get a warm light at night; none by day.</summary>
        private void LightInsides(Vector3 eye, bool night, int count)
        {
            LitCount = 0;
            count = Mathf.Clamp(count, 0, _lights.Count);
            if (!night || count == 0)
            {
                foreach (var l in _lights) l.enabled = false;
                return;
            }
            var nearest = new List<(float d, int i)>();
            for (var i = 0; i < _buildings.Count; i++)
            {
                var p = _buildings[i].Data.position;
                var d = (new Vector2(p.x - eye.x, p.z - eye.z)).sqrMagnitude;
                if (d < 90f * 90f) nearest.Add((d, i));
            }
            nearest.Sort((a, b) => a.d.CompareTo(b.d));
            for (var k = 0; k < _lights.Count; k++)
            {
                var light = _lights[k];
                if (k >= count || k >= nearest.Count) { light.enabled = false; continue; }
                var b = _buildings[nearest[k].i];
                light.transform.position = b.Data.position + Vector3.up * Mathf.Min(2.4f, b.Kind.wallHeight * 0.7f);
                light.range = _environment.nightLightRange;
                light.intensity = _environment.nightLightIntensity;
                light.color = _environment.nightLightColour;
                light.enabled = true;
                LitCount++;
            }
        }

        private void SetCut(int i, bool cut)
        {
            var b = _buildings[i];
            if (b.Roof != null) b.Roof.enabled = !cut;
            if (b.Shell != null)
                b.Shell.localScale = cut ? new Vector3(1f, Mathf.Clamp01(_environment.cutAwayHeight / Mathf.Max(0.5f, b.Kind.wallHeight)), 1f) : Vector3.one;
        }

        /// <summary>The enterable building whose footprint holds <paramref name="p"/> (a little grown), as an index into this view's list; -1 for none.</summary>
        public int BuildingAt(Vector3 p)
        {
            if (!_cells.TryGetValue(Key(Cell(p.x), Cell(p.z)), out var near)) return -1;
            foreach (var i in near)
            {
                var b = _buildings[i].Data;
                if (p.y > b.position.y + _buildings[i].Kind.wallHeight + 4f) continue; // well above it (a camera over the roofs): not inside
                if (TownPlanner.Contains(new Vector2(b.position.x, b.position.z), b.yaw, b.footprint, p.x, p.z, 0.3f)) return i;
            }
            return -1;
        }

        private static int Cell(float v) => Mathf.FloorToInt(v / ChunkSize);
        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
    }
}
