using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace HunterSystem.Game
{
    /// <summary>
    /// Draws the overworld's dressing (ticket 49). Scattered nature is drawn with GPU instancing, one call per
    /// kind and submesh per loaded tile, and only on tiles within the kind's draw distance of the camera, so
    /// grass stays close and trees reach far. It comes and goes with the tiles. Buildings are ordinary scene
    /// objects, made once, and stay in view from afar.
    /// </summary>
    public sealed class EnvironmentView
    {
        private const int MaxPerCall = 1023;

        private readonly EnvironmentAsset _environment;
        private readonly float _tileSize;
        private readonly Dictionary<TileCoord, (Vector3 centre, Matrix4x4[][] props)> _tiles = new Dictionary<TileCoord, (Vector3, Matrix4x4[][])>();
        private readonly RenderParams[][] _params;
        private readonly bool[] _drawable;

        public EnvironmentView(EnvironmentAsset environment, float tileSize)
        {
            _environment = environment;
            _tileSize = tileSize;
            var kinds = environment != null ? environment.props : new EnvironmentAsset.PropKind[0];
            _params = new RenderParams[kinds.Length][];
            _drawable = new bool[kinds.Length];
            for (var k = 0; k < kinds.Length; k++)
            {
                var kind = kinds[k];
                if (kind?.mesh == null || kind.materials == null) { _params[k] = new RenderParams[0]; continue; }
                var count = Mathf.Min(kind.mesh.subMeshCount, kind.materials.Length);
                _params[k] = new RenderParams[count];
                _drawable[k] = count > 0;
                for (var i = 0; i < count; i++)
                {
                    var material = kind.materials[i];
                    if (material == null || !material.enableInstancing)
                    {
                        Debug.LogWarning($"Environment kind '{kind.id}': material {i} is missing or not set for GPU instancing, so it is not drawn.");
                        _drawable[k] = false;
                        continue;
                    }
                    _params[k][i] = new RenderParams(material)
                    {
                        shadowCastingMode = kind.castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true,
                    };
                }
            }
        }

        public int TileCount => _tiles.Count;

        /// <summary>How many pieces of nature the loaded tiles hold, all kinds together.</summary>
        public int PieceCount
        {
            get
            {
                var n = 0;
                foreach (var t in _tiles.Values) foreach (var list in t.props) n += list.Length;
                return n;
            }
        }

        public void AddTile(TileCoord tile, Vector3 centre, Matrix4x4[][] props)
        {
            if (props == null) return;
            _tiles[tile] = (centre, props);
        }

        public void RemoveTile(TileCoord tile) => _tiles.Remove(tile);

        /// <summary>Draws this frame's nature for the camera at <paramref name="eye"/>.</summary>
        public void Draw(Vector3 eye)
        {
            if (_environment == null) return;
            var halfDiagonal = _tileSize * 0.7072f;
            var kinds = _environment.props;
            foreach (var (centre, props) in _tiles.Values)
            {
                var distance = Mathf.Max(0f, Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(centre.x, centre.z)) - halfDiagonal);
                for (var k = 0; k < props.Length && k < kinds.Length; k++)
                {
                    var list = props[k];
                    if (list.Length == 0 || !_drawable[k] || distance > kinds[k].drawDistance) continue;
                    for (var sub = 0; sub < _params[k].Length; sub++)
                        for (var start = 0; start < list.Length; start += MaxPerCall)
                            Graphics.RenderMeshInstanced(_params[k][sub], kinds[k].mesh, sub, list, Mathf.Min(MaxPerCall, list.Length - start), start);
                }
            }
        }

        // --- Town props (ticket 87): instanced, by kind and region, in 64 m chunks drawn only near the camera -------

        private const float ChunkSize = 64f;

        private sealed class PropChunk
        {
            public Vector3 Centre;
            public readonly List<Matrix4x4> Building = new List<Matrix4x4>();
            public Matrix4x4[] Matrices;
        }

        private sealed class PropGroup
        {
            public Mesh Mesh;
            public RenderParams[] Params;
            public float DrawDistance;
            public readonly Dictionary<long, PropChunk> Chunks = new Dictionary<long, PropChunk>();
        }

        private readonly Dictionary<string, PropGroup> _townProps = new Dictionary<string, PropGroup>();

        /// <summary>How many town props (lamps, fences, crates…) are set up for instanced drawing.</summary>
        public int TownPropCount
        {
            get
            {
                var n = 0;
                foreach (var g in _townProps.Values) foreach (var c in g.Chunks.Values) n += c.Matrices != null ? c.Matrices.Length : 0;
                return n;
            }
        }

        /// <summary>Takes the overworld's small props (kinds marked instanced) for instanced drawing.</summary>
        public void AddTownProps(EnvironmentAsset environment, OverworldAsset overworld)
        {
            if (environment == null || overworld == null) return;
            foreach (var b in overworld.Buildings)
            {
                var kind = b != null ? environment.Building(b.kindId) : null;
                if (kind == null || !kind.instanced || kind.mesh == null) continue;
                var key = kind.id + "|" + b.region;
                if (!_townProps.TryGetValue(key, out var group))
                {
                    var materials = environment.MaterialsFor(kind, b.region);
                    var count = Mathf.Min(kind.mesh.subMeshCount, materials.Length);
                    group = new PropGroup { Mesh = kind.mesh, Params = new RenderParams[count], DrawDistance = kind.drawDistance };
                    for (var i = 0; i < count; i++)
                    {
                        if (materials[i] == null || !materials[i].enableInstancing)
                        {
                            Debug.LogWarning($"Town prop '{kind.id}': material {i} is missing or not set for GPU instancing, so it is not drawn.");
                            group.Params = new RenderParams[0];
                            break;
                        }
                        group.Params[i] = new RenderParams(materials[i]) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }; // small town props cast no shadow (ticket 170)
                    }
                    _townProps[key] = group;
                }
                var cx = Mathf.FloorToInt(b.position.x / ChunkSize);
                var cz = Mathf.FloorToInt(b.position.z / ChunkSize);
                var chunkKey = ((long)cx << 32) ^ (uint)cz;
                if (!group.Chunks.TryGetValue(chunkKey, out var chunk))
                    group.Chunks[chunkKey] = chunk = new PropChunk { Centre = new Vector3((cx + 0.5f) * ChunkSize, 0f, (cz + 0.5f) * ChunkSize) };
                // A piece made longer or shorter than its kind (a run of wall, ticket 88) is stretched along its length to its footprint.
                var stretch = kind.footprint.x > 0.01f && b.footprint.x > 0.01f ? b.footprint.x / kind.footprint.x : 1f;
                chunk.Building.Add(Matrix4x4.TRS(b.position, Quaternion.Euler(0f, b.yaw, 0f), new Vector3(stretch, 1f, 1f)));
            }
            foreach (var group in _townProps.Values)
                foreach (var chunk in group.Chunks.Values)
                {
                    chunk.Matrices = chunk.Building.ToArray();
                    chunk.Building.Clear();
                }
        }

        /// <summary>Draws this frame's town props near <paramref name="eye"/>.</summary>
        public void DrawTownProps(Vector3 eye)
        {
            var halfDiagonal = ChunkSize * 0.7072f;
            foreach (var group in _townProps.Values)
            {
                if (group.Params.Length == 0) continue;
                foreach (var chunk in group.Chunks.Values)
                {
                    if (Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(chunk.Centre.x, chunk.Centre.z)) - halfDiagonal > group.DrawDistance) continue;
                    for (var sub = 0; sub < group.Params.Length; sub++)
                        for (var start = 0; start < chunk.Matrices.Length; start += MaxPerCall)
                            Graphics.RenderMeshInstanced(group.Params[sub], group.Mesh, sub, chunk.Matrices, Mathf.Min(MaxPerCall, chunk.Matrices.Length - start), start);
                }
            }
        }

        /// <summary>Puts every building in the overworld into the scene under <paramref name="parent"/>, standing on the ground.</summary>
        /// <summary>The LOD bias the High level is set to in the quality settings; the lower levels set less, so they draw nearer.</summary>
        public const float HighLodBias = 2f;

        /// <summary>
        /// The screen height (a fraction of the screen) below which a thing of <paramref name="size"/> metres is not drawn, so that on High
        /// (<see cref="HighLodBias"/>) it is drawn out to <paramref name="distance"/> metres (ticket 170). A 60 degree view.
        /// </summary>
        public static float CullHeight(float size, float distance) =>
            Mathf.Clamp(HighLodBias * size / (2f * Mathf.Max(1f, distance) * Mathf.Tan(30f * Mathf.Deg2Rad)), 0.0001f, 1f);

        /// <summary>A building you walk into (ticket 172), as placed: its walls (cut down while a hunter is inside) and its roof (hidden then).</summary>
        public sealed class EnterableBuilding
        {
            public int Index;
            public OverworldAsset.BuildingData Data;
            public EnvironmentAsset.BuildingKind Kind;
            public Transform Shell;
            public Renderer Roof;
            public Material Door;
        }

        public static int PlaceBuildings(EnvironmentAsset environment, OverworldAsset overworld, Transform parent, List<EnterableBuilding> enterable = null)
        {
            if (environment == null || overworld == null) return 0;
            var root = new GameObject("Buildings");
            root.transform.SetParent(parent, false);
            var made = 0;
            for (var index = 0; index < overworld.Buildings.Count; index++)
            {
                var b = overworld.Buildings[index];
                var kind = b != null ? environment.Building(b.kindId) : null;
                if (kind?.mesh == null || kind.instanced) continue; // small props are drawn instanced (ticket 87)
                var go = new GameObject(kind.id);
                go.transform.SetParent(root.transform, false);
                go.transform.SetPositionAndRotation(b.position, Quaternion.Euler(0f, b.yaw, 0f));
                var materials = environment.MaterialsFor(kind, b.region); // its region's look (ticket 84)
                var renderers = new List<Renderer>();
                var walkedInto = kind.roof != null && Interiors.IsEnterable(kind.role) && !b.walkable;
                if (walkedInto)
                {
                    // Ticket 172: the shell (walls, floor, door frame) and the roof apart, so the roof can hide and the walls be cut down while a hunter is inside.
                    var shell = Part(go.transform, "Shell", kind.mesh, materials);
                    var roof = Part(go.transform, "Roof", kind.roof, new[] { materials.Length > 1 ? materials[1] : materials[0] });
                    renderers.Add(shell);
                    renderers.Add(roof);
                    enterable?.Add(new EnterableBuilding { Index = index, Data = b, Kind = kind, Shell = shell.transform, Roof = roof, Door = materials.Length > 2 ? materials[2] : materials[0] });
                }
                else
                {
                    go.AddComponent<MeshFilter>().sharedMesh = kind.mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = materials;
                    renderers.Add(renderer);
                }
                // Drawn out to its own distance, then not at all (ticket 170): one LOD whose height is where it stops. The GPU Resident Drawer batches the
                // buildings by mesh, so the old runtime "static" flag (which did nothing) is gone.
                var group = go.AddComponent<LODGroup>();
                var bounds = kind.mesh.bounds;
                if (walkedInto) bounds.Encapsulate(kind.roof.bounds);
                var size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                group.SetLODs(new[] { new LOD(CullHeight(size, kind.farDistance), renderers.ToArray()) });
                group.RecalculateBounds();
                made++;
            }
            return made;
        }

        private static MeshRenderer Part(Transform parent, string name, Mesh mesh, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return renderer;
        }
    }
}
