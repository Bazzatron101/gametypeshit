using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// Makes a scene an overworld scene (tickets 39 and 40). The simulation runner gives its config this
    /// world's tiled ground and markers. Tiles stream in and out as players move (ADR 0020): a client
    /// around its own player, the host around every player. A tile's ground and its shown mesh are made
    /// off the main thread from the same file, so the art and the rules cannot drift. Every tile always has
    /// a far version from the coarse map, shown until its full tile arrives. The Unity Terrain tiles are only
    /// the editing surface: tagged EditorOnly, so builds never carry them, and hidden in play in the editor.
    /// </summary>
    [DefaultExecutionOrder(-100)] // before the runner reads it
    public sealed class OverworldScene : MonoBehaviour
    {
        [SerializeField] private OverworldAsset overworld;
        [SerializeField, Tooltip("One per TerrainSurface: grass, rock, climbable, sand, road, water (the water material if left out)")] private Material[] surfaceMaterials = new Material[0];
        [SerializeField] private Material waterMaterial;
        [SerializeField, Tooltip("The blended ground (ticket 173): a material whose shader colours by the mesh's vertex colours. Empty draws the first surface material.")] private Material groundMaterial;
        [SerializeField] private Material gateMaterial;
        [SerializeField, Min(0f), Tooltip("Tiles this close to a player are loaded. Set for a mount (16 m/s), not walking.")] private float loadRadius = 600f;
        [SerializeField, Min(0f), Tooltip("Tiles further than this from every player are dropped")] private float unloadRadius = 800f;
        [SerializeField, Tooltip("Editor only: where the heights come from (an OverworldSourceAsset), for the menu's generate and bake")] private ScriptableObject source;
        [SerializeField, Tooltip("Nature and buildings to dress the world with (ticket 49); none leaves it bare")] private EnvironmentAsset environment;

        private TiledGround _ground;
        private TileStreamer _streamer;
        private SimulationRunner _runner;
        private readonly Dictionary<TileCoord, (MeshRenderer far, GameObject near)> _shown = new Dictionary<TileCoord, (MeshRenderer, GameObject)>();
        private EnvironmentView _environmentView;
        private EnvironmentScatter.World _scatter;
        private GroundMesh.Inputs _meshInputs;
        private GroundCover _cover;
        private InteriorView _interiors;
        private readonly List<Vector3> _people = new List<Vector3>();
        private readonly List<TownspersonState> _folk = new List<TownspersonState>();

        // The detail rings (ticket 173): each loaded tile's ground, the cell it is drawn at now, and any finer or coarser mesh being built for it.
        private readonly Dictionary<TileCoord, IGround> _tileGrounds = new Dictionary<TileCoord, IGround>();
        private readonly Dictionary<TileCoord, float> _tileCells = new Dictionary<TileCoord, float>();
        private readonly Dictionary<TileCoord, (Task<GroundMesh.MeshData> task, float cell)> _rebuilds = new Dictionary<TileCoord, (Task<GroundMesh.MeshData>, float)>();
        private readonly List<TileCoord> _ringScratch = new List<TileCoord>();

        /// <summary>A tile already drawn at one cell size changes only once the camera is this much past the ring's edge, so it does not flicker between two.</summary>
        public const float RingHysteresis = 20f;

        /// <summary>Meshes built at once for tiles changing ring; finished ones are swapped in one a frame.</summary>
        public const int MaxRingBuilds = 2;

        /// <summary>What a tile brings besides its ground: its near mesh, the cell size it was built at, and its nature (ticket 49).</summary>
        private sealed class TileShown
        {
            public GroundMesh.MeshData Mesh;
            public float Cell;
            public Matrix4x4[][] Props;
        }

        public OverworldAsset Overworld => overworld;
        public ScriptableObject Source => source;
        public EnvironmentAsset Environment => environment;

        /// <summary>The nature on the loaded tiles, once the scene is playing (null with no environment).</summary>
        public EnvironmentView EnvironmentView => _environmentView;
        public TiledGround Ground => _ground;
        public TileStreamer Streamer => _streamer;

        /// <summary>The insides of the buildings (ticket 172), or null with no environment.</summary>
        public InteriorView Interiors => _interiors;

        /// <summary>The ground cover round the camera (ticket 173), or null with no environment.</summary>
        public GroundCover Cover => _cover;

        /// <summary>The cell size each loaded tile is drawn at now (ticket 173).</summary>
        public IReadOnlyDictionary<TileCoord, float> TileCells => _tileCells;

        /// <summary>The graphics level: 0 Low, 1 Medium, 2 High (the quality settings' order).</summary>
        public static int GraphicsLevel => QualitySettings.GetQualityLevel();

        /// <summary>The shown ground's root, once built.</summary>
        public GameObject Shown { get; private set; }

        /// <summary>The tiles shown in full detail now (their near mesh is up).</summary>
        public IEnumerable<TileCoord> ShownNear => _shown.Where(p => p.Value.near != null).Select(p => p.Key);

        /// <summary>Gives the runner's config this world. Does nothing (flat ground) without a baked asset.</summary>
        public void ApplyTo(SimulationConfig config)
        {
            if (overworld == null || !overworld.IsBaked)
            {
                Debug.LogWarning($"{name}: no baked overworld yet, so the ground is flat. Run Hunter System > Overworld > Bake.", this);
                return;
            }
            _ground ??= overworld.CreateTiledGround();
            overworld.ApplyTo(config, _ground);
        }

        /// <summary>Changes the streaming radii (tests, and tuning in play).</summary>
        public void SetRadii(float load, float unload)
        {
            loadRadius = load;
            unloadRadius = unload;
            if (_streamer != null) _streamer = NewStreamer();
        }

        private void Awake()
        {
            if (!Application.isPlaying) return;
            if (GetComponent<MountHud>() == null) gameObject.AddComponent<MountHud>(); // says why R does nothing (ticket 42)
            if (GetComponent<MapScreen>() == null) gameObject.AddComponent<MapScreen>(); // M opens the map (ticket 137)
            if (GetComponent<DayNightLight>() == null) gameObject.AddComponent<DayNightLight>(); // the sun follows the world's clock (ticket 141)
            if (GetComponent<GatheringView>() == null) gameObject.AddComponent<GatheringView>(); // spots and the E prompt (ticket 128)
            if (GetComponent<RecipePageView>() == null) gameObject.AddComponent<RecipePageView>(); // recipe pages (ticket 145)
            if (GetComponent<PlaceNameHud>() == null) gameObject.AddComponent<PlaceNameHud>(); // names each place and its trade on the way in (ticket 85)
            if (GetComponent<TownsfolkView>() == null) gameObject.AddComponent<TownsfolkView>(); // the townsfolk, and talking to them (ticket 171)
            if (FindAnyObjectByType<ShopPanel>() == null) gameObject.AddComponent<ShopPanel>(); // every town's shops sell (ticket 172)
            foreach (var terrain in FindObjectsByType<Terrain>(FindObjectsSortMode.None)) terrain.gameObject.SetActive(false);
            if (overworld == null || !overworld.IsBaked) return;
            _ground ??= overworld.CreateTiledGround();
            overworld.DistanceToRoad(0f, 0f); // fills its cache here, so tile meshes can read it off the main thread
            overworld.IsUnderBuilding(0f, 0f); // likewise
            _scatter = ScatterWorld(environment, overworld);
            _meshInputs = MeshInputs(environment, overworld);
            if (environment != null && environment.cover != null && environment.cover.Length > 0)
                _cover = new GroundCover(environment.cover, new GroundCover.Rules
                {
                    Ground = _ground, SeaLevel = overworld.SeaLevel, SandAboveSea = overworld.SandAboveSea,
                    DistanceToRoad = overworld.DistanceToRoad, UnderBuilding = overworld.IsUnderBuilding, Seed = environment.seed + 173,
                })
                {
                    Density = EnvironmentAsset.ForLevel(environment.coverDensityByLevel, GraphicsLevel),
                    DistanceScale = EnvironmentAsset.ForLevel(environment.coverDistanceByLevel, GraphicsLevel),
                };
            _environmentView = environment != null ? new EnvironmentView(environment, _ground.TileSize) : null;
            Shown = BuildFarGround();
            var enterable = new List<EnvironmentView.EnterableBuilding>();
            EnvironmentView.PlaceBuildings(environment, overworld, Shown.transform, enterable);
            _interiors = environment != null ? new InteriorView(environment, overworld, enterable, Shown.transform) : null; // walked into (ticket 172)
            _environmentView?.AddTownProps(environment, overworld); // lamps, crates, fences… drawn instanced (ticket 87)
            BuildBridges(Shown.transform);
            _streamer = NewStreamer();

            // The first tiles load before anyone moves: around the scene's players and the town.
            var starts = FindObjectsByType<PlayerView>(FindObjectsSortMode.None).Select(v => ToVec3(v.transform.position)).ToList();
            if (overworld.HasTown) starts.Add(ToVec3(overworld.TownCentre));
            _streamer.LoadNow(starts);
        }

        /// <summary>
        /// Draws each bridge (developer playtest, 2026-11-17): a deck along its points, a rail each side, and piers
        /// down into the water every few segments. Greybox shapes until there is a model; the water shows under it.
        /// </summary>
        private void BuildBridges(Transform parent)
        {
            if (overworld.Bridges.Count == 0) return;
            var root = new GameObject("Bridges").transform;
            root.SetParent(parent, false);
            var deckMaterial = SurfaceMaterial(TerrainSurface.Road);
            var stoneMaterial = SurfaceMaterial(TerrainSurface.Rock);
            foreach (var bridge in overworld.Bridges)
            {
                if (bridge == null || bridge.points == null || bridge.points.Count < 2) continue;
                var holder = new GameObject("Bridge: " + bridge.label).transform;
                holder.SetParent(root, false);
                for (var i = 0; i + 1 < bridge.points.Count; i++)
                {
                    var a = bridge.points[i];
                    var b = bridge.points[i + 1];
                    var along = b - a;
                    if (along.sqrMagnitude < 1e-4f) continue;
                    var rotation = Quaternion.LookRotation(along.normalized, Vector3.up);
                    var middle = (a + b) / 2f;
                    var length = along.magnitude + 0.05f;
                    var width = bridge.halfWidth * 2f;
                    Block(holder, "Deck", middle + rotation * new Vector3(0f, -0.25f, 0f), rotation, new Vector3(width, 0.5f, length), deckMaterial);
                    foreach (var side in new[] { -1f, 1f })
                        Block(holder, "Rail", middle + rotation * new Vector3(side * (bridge.halfWidth - 0.15f), 0.5f, 0f), rotation, new Vector3(0.3f, 1f, length), stoneMaterial);
                    if (i % 3 == 1)
                        Block(holder, "Pier", a + new Vector3(0f, -6.25f, 0f), Quaternion.Euler(0f, rotation.eulerAngles.y, 0f), new Vector3(width * 0.8f, 12f, 1.2f), stoneMaterial);
                }
            }
        }

        private Material SurfaceMaterial(TerrainSurface surface)
        {
            var index = (int)surface;
            return surfaceMaterials != null && index < surfaceMaterials.Length ? surfaceMaterials[index] : null;
        }

        private static void Block(Transform parent, string name, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            Destroy(block.GetComponent<Collider>());
            block.transform.SetParent(parent, false);
            block.transform.SetPositionAndRotation(position, rotation);
            block.transform.localScale = scale;
            if (material != null) block.GetComponent<Renderer>().sharedMaterial = material;
        }

        private TileStreamer NewStreamer()
        {
            if (_streamer != null)
                foreach (var tile in _ground.Loaded.ToList()) { _ground.RemoveTile(tile); OnTileUnloaded(tile); }
            var streamer = new TileStreamer(_ground, LoadTile, loadRadius, unloadRadius);
            streamer.TileLoaded += OnTileLoaded;
            streamer.TileUnloaded += OnTileUnloaded;
            return streamer;
        }

        private void Start() => _runner = FindAnyObjectByType<SimulationRunner>();

        private void LateUpdate()
        {
            if (_environmentView == null || !WorldShown) return; // no trees inside a gate
            var eye = Eye;
            _environmentView.Draw(eye);
            _environmentView.DrawTownProps(eye);
            if (_cover != null)
            {
                _cover.SetLevel(EnvironmentAsset.ForLevel(environment.coverDensityByLevel, GraphicsLevel), EnvironmentAsset.ForLevel(environment.coverDistanceByLevel, GraphicsLevel)); // the level can change in play
                _cover.Draw(eye);
            }
            DrawInteriors(eye);
        }

        /// <summary>The insides (ticket 172): cut away the building the local hunter or the camera is in, furniture and doors near, lights at night.</summary>
        private void DrawInteriors(Vector3 eye)
        {
            if (_interiors == null) return;
            var world = _runner != null ? _runner.World : null;
            Vector3? hunter = null;
            _people.Clear();
            var night = false;
            if (world != null)
            {
                var me = _runner.LocalPlayerId;
                if (me.HasValue && world.HasPlayer(me.Value)) { var p = world.GetPlayer(me.Value).Position; hunter = new Vector3(p.X, p.Y, p.Z); }
                foreach (var (_, position) in world.PlayerPositions()) _people.Add(new Vector3(position.X, position.Y, position.Z));
                world.CopyTownsfolk(_folk);
                foreach (var t in _folk) _people.Add(new Vector3(t.Position.X, t.Position.Y, t.Position.Z));
                var hour = world.HourOfDay;
                night = hour >= 20f || hour < 6.5f;
            }
            _interiors.Draw(eye, hunter, _people, night, GraphicsLevel);
        }

        /// <summary>Where the camera is (the scene's main camera), or the origin with none.</summary>
        private static Vector3 Eye => Camera.main != null ? Camera.main.transform.position : Vector3.zero;

        /// <summary>
        /// The colours and rules the shown ground is painted with (ticket 173), copied on the main thread so tiles can be built off it: the
        /// environment's ground look, and each region's tint blended across the map from the gates' regions.
        /// </summary>
        public static GroundMesh.Inputs MeshInputs(EnvironmentAsset environment, OverworldAsset overworld)
        {
            overworld.DistanceToRoad(0f, 0f);
            overworld.IsUnderBuilding(0f, 0f);
            var look = environment != null ? environment.ground : new EnvironmentAsset.GroundLook();
            var inputs = new GroundMesh.Inputs
            {
                SeaLevel = overworld.SeaLevel, SandAboveSea = overworld.SandAboveSea, DistanceToRoad = overworld.DistanceToRoad,
                UnderBuilding = overworld.IsUnderBuilding, Palette = look.ToPalette(), CoarsestNeighbourStep = overworld.HorizonMeshCellSize,
                Seed = environment != null ? environment.seed + 17 : 173,
            };
            // Each region's tint at every tile corner, from the nearest gate's region; blended between corners, so regions fade into each other.
            var gates = overworld.Gates.Where(g => g != null && !string.IsNullOrEmpty(g.region)).ToList();
            if (gates.Count == 0) return inputs;
            var size = overworld.TileSize;
            var nx = overworld.TilesX + 1;
            var nz = overworld.TilesZ + 1;
            var tints = new Color[nx * nz];
            for (var j = 0; j < nz; j++)
            for (var i = 0; i < nx; i++)
            {
                var x = overworld.Origin.x + i * size;
                var z = overworld.Origin.y + j * size;
                var best = gates[0];
                var bestDistance = float.MaxValue;
                foreach (var g in gates)
                {
                    var d = (g.entrance.x - x) * (g.entrance.x - x) + (g.entrance.z - z) * (g.entrance.z - z);
                    if (d < bestDistance) { bestDistance = d; best = g; }
                }
                tints[j * nx + i] = look.TintOf(best.region);
            }
            var originX = overworld.Origin.x;
            var originZ = overworld.Origin.y;
            inputs.RegionTint = (x, z) =>
            {
                var gx = Mathf.Clamp((x - originX) / size, 0f, nx - 1.001f);
                var gz = Mathf.Clamp((z - originZ) / size, 0f, nz - 1.001f);
                var i = (int)gx;
                var j = (int)gz;
                var fx = gx - i;
                var fz = gz - j;
                var south = Color.Lerp(tints[j * nx + i], tints[j * nx + i + 1], fx);
                var north = Color.Lerp(tints[(j + 1) * nx + i], tints[(j + 1) * nx + i + 1], fx);
                return Color.Lerp(south, north, fz);
            };
            return inputs;
        }

        /// <summary>
        /// Keeps each loaded tile at the detail its distance asks (ticket 173): close-up tiles at the finest cell, the middle ring coarser, the
        /// rest coarser still. A tile changing ring has its new mesh built off the main thread and swapped in when done.
        /// </summary>
        private void UpdateRings(Vector3 eye)
        {
            var level = GraphicsLevel;
            // Finished builds go in, one a frame.
            _ringScratch.Clear();
            foreach (var pair in _rebuilds) if (pair.Value.task.IsCompleted) _ringScratch.Add(pair.Key);
            var swapped = false;
            foreach (var tile in _ringScratch)
            {
                var (task, cell) = _rebuilds[tile];
                if (swapped) break;
                _rebuilds.Remove(tile);
                if (task.IsFaulted || !_tileGrounds.ContainsKey(tile) || !_shown.TryGetValue(tile, out var shown) || shown.near == null) continue;
                var filter = shown.near.GetComponent<MeshFilter>();
                var old = filter.sharedMesh;
                filter.sharedMesh = GroundMesh.ToMesh(task.Result);
                Destroy(old);
                _tileCells[tile] = cell;
                swapped = true;
            }
            if (_rebuilds.Count >= MaxRingBuilds) return;
            foreach (var pair in _tileGrounds)
            {
                if (_rebuilds.Count >= MaxRingBuilds) break;
                var tile = pair.Key;
                if (_rebuilds.ContainsKey(tile) || !_tileCells.TryGetValue(tile, out var current)) continue;
                var distance = DistanceToTile(eye, tile);
                var wanted = overworld.CellForDistance(distance, level);
                if (Mathf.Approximately(wanted, current)) continue;
                // Only past the ring's edge by the hysteresis: the cell it would want a little nearer or further must agree.
                if (!Mathf.Approximately(overworld.CellForDistance(distance + (wanted > current ? -RingHysteresis : RingHysteresis), level), wanted)) continue;
                var ground = pair.Value;
                var corner = _ground.CornerOf(tile);
                var size = _ground.TileSize;
                var inputs = _meshInputs;
                _rebuilds[tile] = (Task.Run(() => GroundMesh.BuildData(ground, corner.X, corner.Z, size, wanted, inputs)), wanted);
            }
        }

        /// <summary>How far (x, z) of <paramref name="eye"/> is from the tile, 0 inside it.</summary>
        private float DistanceToTile(Vector3 eye, TileCoord tile) => _ground.DistanceToTile(new Vec3(eye.x, 0f, eye.z), tile);

        /// <summary>
        /// The scatter's view of this world (ticket 49), made on the main thread: the kinds' rules, the sea and
        /// beach, roads, and the clear areas (the town, each gate entrance, each building).
        /// </summary>
        public static EnvironmentScatter.World ScatterWorld(EnvironmentAsset environment, OverworldAsset overworld)
        {
            if (environment == null || overworld == null) return null;
            var clear = new List<EnvironmentScatter.ClearArea>();
            if (overworld.HasTown) clear.Add(new EnvironmentScatter.ClearArea(overworld.TownCentre.x, overworld.TownCentre.z, overworld.TownRadius));
            foreach (var gate in overworld.Gates) clear.Add(new EnvironmentScatter.ClearArea(gate.entrance.x, gate.entrance.z, 6f));
            foreach (var b in overworld.Buildings)
                if (b != null) clear.Add(new EnvironmentScatter.ClearArea(b.position.x, b.position.z, b.footprint.magnitude / 2f + 1f));
            var kinds = new EnvironmentScatter.Rules[environment.props.Length];
            for (var i = 0; i < kinds.Length; i++)
            {
                var kind = environment.props[i];
                // Small dressing (grass, flowers, mushrooms, bushes: drawn near) thins on the lower graphics levels (ticket 173); trees and rocks keep theirs.
                var density = kind != null && !kind.tree && kind.drawDistance <= 250f ? EnvironmentAsset.ForLevel(environment.smallNatureByLevel, GraphicsLevel) : 1f;
                kinds[i] = kind != null ? EnvironmentScatter.Rules.From(kind, i, density) : default;
            }
            overworld.DistanceToRoad(0f, 0f);
            return new EnvironmentScatter.World
            {
                Seed = environment.seed, Kinds = kinds, SeaLevel = overworld.SeaLevel, SandAboveSea = overworld.SandAboveSea,
                DistanceToRoad = overworld.DistanceToRoad, Clear = clear.ToArray(),
            };
        }

        private void Update()
        {
            if (_streamer == null) return;
            if (_runner == null) _runner = FindAnyObjectByType<SimulationRunner>();
            var world = _runner != null ? _runner.World : null;
            if (world == null) return;
            ShowWorld(!InsideAGate(world));
            if (InsideAGate(world)) return; // the tiles round the entrance stay loaded for the way back out
            _streamer.Update(Centres(world));
            UpdateRings(Eye);
            GiveMountForTesting(world);
        }

        /// <summary>
        /// True while the party is inside a gate. A gate's rooms are laid out round the origin, in their own space, so
        /// the overworld (ground, sea, buildings, nature) is hidden meanwhile: otherwise its hills would show through
        /// the dungeon.
        /// </summary>
        public static bool InsideAGate(SimulationWorld world) => world.HasGate && !world.InOverworld;

        /// <summary>Whether the overworld is drawn now (false while the party is inside a gate).</summary>
        public bool WorldShown { get; private set; } = true;

        private void ShowWorld(bool show)
        {
            if (show == WorldShown) return;
            WorldShown = show;
            // Everything this scene drew, and anything else placed under it to look at (the gate board); markers are data, not drawn.
            foreach (Transform child in transform)
                if (child.GetComponent<OverworldMarker>() == null) child.gameObject.SetActive(show);
        }

        /// <summary>
        /// Development builds only: F2 gives the local player's character a mount (ticket 42) before the D-rank
        /// promotion brings it (ticket 25). On the host or offline; a guest's world is the host's to change.
        /// </summary>
        private void GiveMountForTesting(SimulationWorld world)
        {
            if (!Debug.isDebugBuild || UnityEngine.InputSystem.Keyboard.current == null || !UnityEngine.InputSystem.Keyboard.current.f2Key.wasPressedThisFrame) return;
            if (_runner.IsOnline && _runner.Host == null) return;
            var me = _runner.LocalPlayerId;
            if (me.HasValue && world.HasPlayer(me.Value)) world.GrantMount(me.Value);
        }

        /// <summary>Who tiles are loaded for: a client's own player; on the host or offline, every player (ADR 0020).</summary>
        private IEnumerable<Vec3> Centres(SimulationWorld world)
        {
            var isClient = _runner.IsOnline && _runner.Host == null;
            if (isClient)
            {
                var me = _runner.LocalPlayerId;
                if (me.HasValue && world.HasPlayer(me.Value)) yield return world.GetPlayer(me.Value).Position;
                yield break;
            }
            foreach (var id in world.PlayerIds) yield return world.GetPlayer(id).Position;
        }

        /// <summary>Reads, decodes and builds a tile's near mesh contents off the main thread.</summary>
        private Task<TilePayload> LoadTile(TileCoord tile)
        {
            var path = overworld.TilePath(tile);
            var corner = _ground.CornerOf(tile);
            var size = _ground.TileSize;
            var cell = overworld.CellForDistance(DistanceToTile(Eye, tile), GraphicsLevel); // its ring now (ticket 173)
            var inputs = _meshInputs ?? MeshInputs(environment, overworld);
            var scatter = _scatter;
            return Task.Run(() =>
            {
                var ground = GroundBake.Decode(System.IO.File.ReadAllBytes(path));
                var mesh = GroundMesh.BuildData(ground, corner.X, corner.Z, size, cell, inputs);
                var props = scatter != null ? EnvironmentScatter.Scatter(ground, corner.X, corner.Z, size, scatter) : null;
                return new TilePayload { Ground = ground, Extra = new TileShown { Mesh = mesh, Cell = cell, Props = props } };
            });
        }

        private void OnTileLoaded(TileCoord tile, TilePayload payload)
        {
            if (!_shown.TryGetValue(tile, out var shown) || payload.Extra is not TileShown extra) return;
            if (shown.near != null) Destroy(shown.near);
            var near = MeshObject("Near", shown.far.transform.parent, GroundMesh.ToMesh(extra.Mesh), GroundMaterials());
            shown.far.enabled = false;
            _shown[tile] = (shown.far, near.gameObject);
            _tileGrounds[tile] = payload.Ground;
            _tileCells[tile] = extra.Cell;
            _rebuilds.Remove(tile);
            var corner = _ground.CornerOf(tile);
            _environmentView?.AddTile(tile, new Vector3(corner.X + _ground.TileSize / 2f, 0f, corner.Z + _ground.TileSize / 2f), extra.Props);
        }

        private void OnTileUnloaded(TileCoord tile)
        {
            _environmentView?.RemoveTile(tile);
            _tileGrounds.Remove(tile);
            _tileCells.Remove(tile);
            _rebuilds.Remove(tile); // a build under way is dropped when it finishes
            if (!_shown.TryGetValue(tile, out var shown)) return;
            if (shown.near != null)
            {
                Destroy(shown.near.GetComponent<MeshFilter>().sharedMesh);
                Destroy(shown.near);
            }
            shown.far.enabled = true;
            _shown[tile] = (shown.far, null);
        }

        /// <summary>The ground players see before any tile loads: every tile's far version from the coarse map, the sea, and the gates' pillars.</summary>
        private GameObject BuildFarGround()
        {
            var coarse = overworld.LoadCoarse();
            _meshInputs ??= MeshInputs(environment, overworld);
            var root = new GameObject("Overworld (shown)");
            root.transform.SetParent(transform, false);
            for (var z = 0; z < _ground.TilesZ; z++)
            for (var x = 0; x < _ground.TilesX; x++)
            {
                var tile = new TileCoord(x, z);
                var corner = _ground.CornerOf(tile);
                var tileObject = new GameObject($"Tile {x},{z}");
                tileObject.transform.SetParent(root.transform, false);
                tileObject.transform.position = new Vector3(corner.X, 0f, corner.Z);
                var far = MeshObject("Far", tileObject.transform,
                    GroundMesh.ToMesh(GroundMesh.BuildData(coarse, corner.X, corner.Z, _ground.TileSize, overworld.HorizonMeshCellSize, _meshInputs)),
                    GroundMaterials());
                _shown[tile] = (far, null);
            }

            if (waterMaterial != null)
            {
                var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
                water.name = "Sea";
                Destroy(water.GetComponent<Collider>());
                water.transform.SetParent(root.transform, false);
                var width = _ground.MaxX - _ground.OriginX;
                var depth = _ground.MaxZ - _ground.OriginZ;
                water.transform.position = new Vector3(_ground.OriginX + width / 2f, overworld.SeaLevel, _ground.OriginZ + depth / 2f);
                water.transform.localScale = new Vector3(width / 10f, 1f, depth / 10f); // a plane is 10 m across
                water.GetComponent<Renderer>().sharedMaterial = waterMaterial;
            }

            foreach (var site in overworld.Gates)
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pillar.name = $"Gate: {site.gateId}";
                Destroy(pillar.GetComponent<Collider>());
                pillar.transform.SetParent(root.transform, false);
                pillar.transform.position = site.entrance + Vector3.up * 2f;
                pillar.transform.localScale = new Vector3(2.5f, 2f, 2.5f); // 4 m tall
                if (gateMaterial != null) pillar.GetComponent<Renderer>().sharedMaterial = gateMaterial;
            }
            return root;
        }

        /// <summary>The blended ground's two materials (ticket 173): the ground, and rivers and lakes.</summary>
        private Material[] GroundMaterials()
        {
            var ground = groundMaterial != null ? groundMaterial : SurfaceMaterial(TerrainSurface.Grass);
            return new[] { ground, waterMaterial != null ? waterMaterial : ground };
        }

        /// <summary>A material for every surface: rivers and lakes use the water material when the list stops short of them.</summary>
        private Material[] SurfaceMaterials()
        {
            if (surfaceMaterials.Length >= FlatTerrainMesh.SurfaceCount) return surfaceMaterials;
            var all = new Material[FlatTerrainMesh.SurfaceCount];
            for (var i = 0; i < all.Length; i++)
                all[i] = i < surfaceMaterials.Length ? surfaceMaterials[i] : i == (int)TerrainSurface.Water ? waterMaterial : surfaceMaterials.LastOrDefault();
            return all;
        }

        private static MeshRenderer MeshObject(string name, Transform parent, Mesh mesh, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            OptOutOfGpuDrivenDrawing(renderer);
            return renderer;
        }

        /// <summary>
        /// Ticket 173: the ground's tiles are drawn the ordinary way, not by the GPU Resident Drawer. Its GPU occlusion culling (Medium and High,
        /// ticket 170) dropped slopes seen from their foot, so mountains looked see-through. The drawer leaves out any renderer with its own
        /// property block (Unity's rule, and the public way to opt one out), so each tile gets one. Buildings and nature keep the drawer.
        /// </summary>
        public static void OptOutOfGpuDrivenDrawing(Renderer renderer)
        {
            var block = new MaterialPropertyBlock();
            block.SetFloat(NotGpuDriven, 1f);
            renderer.SetPropertyBlock(block);
        }

        /// <summary>The property each ground tile's block carries (unused by any shader): see <see cref="OptOutOfGpuDrivenDrawing"/>.</summary>
        public static readonly int NotGpuDriven = Shader.PropertyToID("_NotGpuDriven");

        private static Vec3 ToVec3(Vector3 v) => new Vec3(v.x, v.y, v.z);

        /// <summary>For editor tooling.</summary>
        public void SetEnvironment(EnvironmentAsset dressing) => environment = dressing;

        /// <summary>For editor tooling.</summary>
        public void Set(OverworldAsset asset, ScriptableObject heightSource, Material[] surfaces, Material water, Material gates, EnvironmentAsset dressing = null, Material blendedGround = null)
        {
            if (blendedGround != null) groundMaterial = blendedGround;
            if (dressing != null) environment = dressing;
            overworld = asset;
            source = heightSource;
            surfaceMaterials = surfaces;
            waterMaterial = water;
            gateMaterial = gates;
        }
    }
}
