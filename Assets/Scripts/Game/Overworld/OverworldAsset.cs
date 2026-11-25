using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// A baked overworld (tickets 39 and 40): how the map is cut into tiles, where each tile's ground file is
    /// (StreamingAssets, loaded as players move, ADR 0020), a coarse map of the whole world (always loaded),
    /// and the hand-placed markers as data: gate entrances, the town, roads and landmarks. Made by the bake
    /// (Hunter System menu), never by hand. <see cref="ApplyTo"/> gives a config its ground and overworld.
    /// </summary>
    public sealed class OverworldAsset : ScriptableObject
    {
        [Serializable]
        public sealed class GateSiteData
        {
            public string gateId;
            public Vector3 entrance;
            public string region;
            public bool knownFromStart;
        }

        [Serializable]
        public sealed class RoadData
        {
            public float halfWidth;
            public List<Vector3> points = new List<Vector3>();
        }

        /// <summary>A building the bake placed (ticket 49): which kind, where, turned how, and the ground it blocks.</summary>
        /// <summary>A bridge's deck (developer playtest, 2026-11-17): points at the deck's height, the water flowing under it.</summary>
        [Serializable]
        public sealed class BridgeData
        {
            public string label;
            public float halfWidth;
            public List<Vector3> points = new List<Vector3>();

            public BridgeDeck ToDeck() => new BridgeDeck(points.ConvertAll(p => new Vec3(p.x, p.y, p.z)), halfWidth);
        }

        [Serializable]
        public sealed class BuildingData
        {
            public string kindId;
            public Vector3 position;
            [Tooltip("Degrees about Y; 0 has the door facing +Z")] public float yaw;
            public Vector2 footprint;
            [Tooltip("The region it stands in, for its look (ticket 84)")] public string region;
            [Tooltip("Walked over rather than round (a stump, a cart track): its ground is not blocked (ticket 85)")] public bool walkable;
        }

        /// <summary>A village, castle town or the guild town (ticket 85): its name, reach and what it lives by.</summary>
        [Serializable]
        public sealed class SettlementData
        {
            public string label;
            public Vector3 centre;
            public float radius;
            public TownStyle style;
            public SettlementTrade trade;

            [Tooltip("The region the town stands in (ticket 91). Empty takes the region of the nearest gate")] public string region;

            /// <summary>How the place is named to players: "Pinewatch, a lumber village".</summary>
            public string Title
            {
                get
                {
                    var what = TradeChooser.Describe(trade, style);
                    return what == null ? label : $"{label}, {what}";
                }
            }
        }

        [Serializable]
        public sealed class LandmarkData
        {
            public string label;
            public Vector3 position;
        }

        [Header("Tiles")]
        [SerializeField, Tooltip("The south-west corner of the map")] private Vector2 origin;
        [SerializeField, Min(1f)] private float tileSize = 250f;
        [SerializeField, Min(1)] private int tilesX = 1;
        [SerializeField, Min(1)] private int tilesZ = 1;
        [SerializeField, Tooltip("Under StreamingAssets: the folder of tile_<x>_<z>.bytes files")] private string tileFolder;
        [SerializeField, Tooltip("The whole world's ground at low detail (GroundBake's format): distant views, and heights where no tile is loaded")] private TextAsset coarse;

        [Header("Markers")]
        [SerializeField] private List<GateSiteData> gates = new List<GateSiteData>();
        [SerializeField] private bool hasTown;
        [SerializeField] private Vector3 townCentre;
        [SerializeField] private float townRadius;
        [SerializeField] private List<RoadData> roads = new List<RoadData>();
        [SerializeField, Tooltip("The towns' streets (ticket 83): drawn and kept clear like roads, but not roads between places")] private List<RoadData> streets = new List<RoadData>();
        [SerializeField] private List<LandmarkData> landmarks = new List<LandmarkData>();
        [SerializeField, Tooltip("Each village, castle town and the guild town, with its trade (ticket 85)")] private List<SettlementData> settlements = new List<SettlementData>();
        [SerializeField, Tooltip("Bridge decks over the water, made by the bake from the recipe's bridge stamps")] private List<BridgeData> bridges = new List<BridgeData>();
        [SerializeField, Tooltip("Laid out by the bake from the environment's buildings (ticket 49); their footprints are blocked in the tiles")] private List<BuildingData> buildings = new List<BuildingData>();

        [SerializeField, Tooltip("Tiles that are all deep sea (ticket 126): not baked, never loaded; each is row * tilesX + column")] private List<int> deepSeaTiles = new List<int>();

        [Header("Rules")]
        [SerializeField] private List<string> startingRegions = new List<string> { "greenmarch" };
        [SerializeField, Min(0.5f)] private float entranceRadius = 3f;
        [SerializeField, Min(1f)] private float findRadius = 20f;
        [SerializeField, Range(0, 100)] private int unopenedRegionXpPercent = 25;

        [Header("Shown ground (built from the baked ground as tiles load)")]
        [SerializeField, Min(0.5f), Tooltip("Facet size close up, in metres")] private float meshCellSize = 4f;
        [SerializeField, Min(1f), Tooltip("Facet size far away, in metres (the coarse map's)")] private float farMeshCellSize = 16f;
        [SerializeField] private float seaLevel = 4f;
        [SerializeField, Min(0f), Tooltip("Ground this far above the sea is drawn as sand")] private float sandAboveSea = 1.2f;

        [NonSerialized] private List<(List<Vector2> line, float halfWidth)> _roadLines;
        [NonSerialized] private List<(Vector2 min, Vector2 max)> _roadBounds;

        /// <summary>Beyond this many metres from every road's edge, <see cref="DistanceToRoad"/> answers infinity: every caller asks only about nearby roads.</summary>
        public const float RoadReach = 60f;
        [NonSerialized] private Dictionary<long, List<BuildingData>> _buildingCells;
        private const float BuildingCellSize = 32f;

        public Vector2 Origin => origin;
        public float TileSize => tileSize;
        public int TilesX => tilesX;
        public int TilesZ => tilesZ;
        public string TileFolder => tileFolder;
        public TextAsset Coarse => coarse;
        public IReadOnlyList<GateSiteData> Gates => gates;
        public bool HasTown => hasTown;
        public Vector3 TownCentre => townCentre;
        public float TownRadius => townRadius;
        public IReadOnlyList<RoadData> Roads => roads;
        public IReadOnlyList<RoadData> Streets => streets;
        public IReadOnlyList<LandmarkData> Landmarks => landmarks;
        public IReadOnlyList<SettlementData> Settlements => settlements;

        /// <summary>The settlement whose reach (x, z) is in, or null out in the open.</summary>
        public SettlementData SettlementAt(float x, float z)
        {
            SettlementData best = null;
            var bestDistance = float.MaxValue;
            foreach (var s in settlements)
            {
                if (s == null) continue;
                var dx = x - s.centre.x;
                var dz = z - s.centre.z;
                var d = dx * dx + dz * dz;
                if (d <= s.radius * s.radius && d < bestDistance) { bestDistance = d; best = s; }
            }
            return best;
        }
        public IReadOnlyList<BridgeData> Bridges => bridges;
        public IReadOnlyList<BuildingData> Buildings => buildings;
        public float MeshCellSize => meshCellSize;
        public float FarMeshCellSize => farMeshCellSize;
        public float SeaLevel => seaLevel;
        public float SandAboveSea => sandAboveSea;

        /// <summary>True once the bake has written tiles for this world.</summary>
        public bool IsBaked => coarse != null && !string.IsNullOrEmpty(tileFolder);

        /// <summary>How far (x, z) is outside the nearest road's width: 0 or less on a road, infinity with none within <see cref="RoadReach"/>. Safe off the main thread once called once on it.</summary>
        public float DistanceToRoad(float x, float z)
        {
            _roadLines ??= roads.Concat(streets ?? new List<RoadData>()).Where(r => r != null && r.points.Count > 0)
                .Select(r => (r.points.ConvertAll(q => new Vector2(q.x, q.z)), r.halfWidth)).ToList(); // streets are drawn as road too
            _roadBounds ??= _roadLines.ConvertAll(r =>
            {
                var min = new Vector2(float.MaxValue, float.MaxValue);
                var max = new Vector2(float.MinValue, float.MinValue);
                foreach (var q in r.line) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
                return (min - Vector2.one * (r.halfWidth + RoadReach), max + Vector2.one * (r.halfWidth + RoadReach));
            });
            var best = float.PositiveInfinity;
            var p = new Vector2(x, z);
            for (var i = 0; i < _roadLines.Count; i++)
            {
                var (min, max) = _roadBounds[i];
                if (p.x < min.x || p.x > max.x || p.y < min.y || p.y > max.y) continue; // far from this road: skip it (hundreds of streets)
                var (line, halfWidth) = _roadLines[i];
                best = Mathf.Min(best, HeightSource.DistanceToLine(p, line, out _) - halfWidth);
            }
            return best;
        }

        /// <summary>Whether a building stands on (x, z). Safe off the main thread once called once on it.</summary>
        public bool IsUnderBuilding(float x, float z)
        {
            if (_buildingCells == null)
            {
                var cells = new Dictionary<long, List<BuildingData>>();
                foreach (var b in buildings)
                {
                    if (b == null) continue;
                    var reach = b.footprint.magnitude / 2f;
                    for (var cz = Cell(b.position.z - reach); cz <= Cell(b.position.z + reach); cz++)
                    for (var cx = Cell(b.position.x - reach); cx <= Cell(b.position.x + reach); cx++)
                    {
                        var key = Key(cx, cz);
                        if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<BuildingData>();
                        list.Add(b);
                    }
                }
                _buildingCells = cells;
            }
            if (!_buildingCells.TryGetValue(Key(Cell(x), Cell(z)), out var near)) return false;
            foreach (var b in near)
                if (TownPlanner.Contains(new Vector2(b.position.x, b.position.z), b.yaw, b.footprint, x, z)) return true;
            return false;
        }

        private static int Cell(float v) => Mathf.FloorToInt(v / BuildingCellSize);
        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        // --- Ground ------------------------------------------------------------------------------------

        public HeightmapGround LoadCoarse()
        {
            if (coarse == null) throw new InvalidOperationException($"{name} has no baked ground: run the bake.");
            return GroundBake.Decode(coarse.bytes);
        }

        /// <summary>A new tiled ground for this world, with only the coarse map loaded: tiles are streamed into it.</summary>
        public IReadOnlyList<int> DeepSeaTiles => deepSeaTiles;

        public bool IsDeepSea(TileCoord tile) => tilesX > 0 && deepSeaTiles.Contains(tile.Z * tilesX + tile.X);

        /// <summary>For the bake (ticket 126): the tiles left unbaked because they are all deep sea.</summary>
        public void SetDeepSeaTiles(IEnumerable<TileCoord> tiles) => deepSeaTiles = new List<int>(tiles.Select(t => t.Z * tilesX + t.X).OrderBy(i => i));

        public TiledGround CreateTiledGround() => new TiledGround(origin.x, origin.y, tileSize, tilesX, tilesZ, LoadCoarse())
        {
            DeepSea = new HashSet<TileCoord>(deepSeaTiles.Select(i => new TileCoord(i % tilesX, i / tilesX))),
            Bridges = bridges.Where(b => b != null && b.points != null && b.points.Count >= 2 && b.halfWidth > 0f).Select(b => b.ToDeck()).ToArray(),
        };

        /// <summary>Where <paramref name="tile"/>'s ground file is.</summary>
        public string TilePath(TileCoord tile) => Path.Combine(Application.streamingAssetsPath, tileFolder, TileFileName(tile));

        public static string TileFileName(TileCoord tile) => $"tile_{tile.X}_{tile.Z}.bytes";

        /// <summary>Reads and decodes one tile now (tools, tests, the first tiles of a scene).</summary>
        public HeightmapGround LoadTile(TileCoord tile) => GroundBake.Decode(File.ReadAllBytes(TilePath(tile)));

        /// <summary>Reads and decodes one tile off the main thread. The path is worked out here, on the calling thread.</summary>
        public Task<HeightmapGround> LoadTileAsync(TileCoord tile)
        {
            var path = TilePath(tile);
            return Task.Run(() => GroundBake.Decode(File.ReadAllBytes(path)));
        }

        /// <summary>The whole world's ground in full detail, every tile read at once. For tools and tests: the game streams tiles instead.</summary>
        public HeightmapGround LoadGround()
        {
            var firstTile = Enumerable.Range(0, tilesX * tilesZ).First(i => !deepSeaTiles.Contains(i)); // a deep-sea tile has no file (ticket 126)
            var first = LoadTile(new TileCoord(firstTile % tilesX, firstTile / tilesX));
            var cells = first.Columns;
            var columns = tilesX * cells;
            var rows = tilesZ * cells;
            var heights = new float[(columns + 1) * (rows + 1)];
            var kinds = new GroundKind[columns * rows];
            for (var tz = 0; tz < tilesZ; tz++)
            for (var tx = 0; tx < tilesX; tx++)
            {
                if (IsDeepSea(new TileCoord(tx, tz)))
                {
                    for (var z = 0; z < cells; z++)
                    for (var x = 0; x < cells; x++) kinds[(tz * cells + z) * columns + tx * cells + x] = GroundKind.Water; // heights stay 0
                    continue;
                }
                var tile = tx == firstTile % tilesX && tz == firstTile / tilesX ? first : LoadTile(new TileCoord(tx, tz));
                for (var z = 0; z <= cells; z++)
                for (var x = 0; x <= cells; x++)
                {
                    var p = new Vec3(tile.OriginX + x * tile.CellSize, 0f, tile.OriginZ + z * tile.CellSize);
                    heights[(tz * cells + z) * (columns + 1) + tx * cells + x] = tile.HeightAt(p);
                    if (x < cells && z < cells)
                        kinds[(tz * cells + z) * columns + tx * cells + x] = tile.KindAt(new Vec3(p.X + tile.CellSize / 2f, 0f, p.Z + tile.CellSize / 2f));
                }
            }
            return new HeightmapGround(origin.x, origin.y, first.CellSize, columns, rows, heights, kinds);
        }

        // --- The config --------------------------------------------------------------------------------

        public OverworldDefinition ToDefinition()
        {
            var overworld = new OverworldDefinition
            {
                EntranceRadius = entranceRadius, FindRadius = findRadius, UnopenedRegionXpPercent = unopenedRegionXpPercent,
                PlanGatherSpots = true, // ticket 128: the spots follow the gates, so a re-bake does not lose them
                PlanRecipePages = true, // ticket 145: so do the recipe pages
            };
            if (hasTown) overworld.TownRadius = townRadius;
            overworld.MapOriginX = origin.x; // the revealed map (ticket 136)
            overworld.MapOriginZ = origin.y;
            overworld.MapWidth = tileSize * tilesX;
            overworld.MapDepth = tileSize * tilesZ;
            foreach (var settlement in settlements)
            {
                if (settlement == null || string.IsNullOrEmpty(settlement.label)) continue;
                overworld.Places.Add(new PlaceSite
                {
                    Id = settlement.label, Name = settlement.label, Position = new Vec3(settlement.centre.x, 0f, settlement.centre.z), Radius = settlement.radius,
                    Region = string.IsNullOrEmpty(settlement.region) ? null : settlement.region,
                    Kind = settlement.style == TownStyle.Castle ? PlaceKind.Castle : settlement.style == TownStyle.GuildTown ? PlaceKind.Town : PlaceKind.Village,
                });
            }
            overworld.StartingRegions.AddRange(startingRegions);
            foreach (var site in gates)
                overworld.Gates.Add(new GateSite
                {
                    GateId = site.gateId, Entrance = new Vec3(site.entrance.x, site.entrance.y, site.entrance.z),
                    Region = site.region, KnownFromStart = site.knownFromStart,
                });
            return overworld;
        }

        /// <summary>
        /// Gives <paramref name="config"/> this world: its ground (<paramref name="ground"/>, or a new tiled ground
        /// with no tiles loaded yet), its gate sites and regions, and the town as the hub's place. The config's
        /// hub must already be set (an overworld needs the town, ticket 38).
        /// </summary>
        public void ApplyTo(SimulationConfig config, IGround ground = null)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));
            config.Ground = ground ?? CreateTiledGround();
            config.Overworld = ToDefinition();
            if (hasTown && config.Hub != null) config.Hub.Centre = new Vec3(townCentre.x, 0f, townCentre.z);
        }

        /// <summary>For the bake, which writes the whole asset at once.</summary>
        public void Set(Vector2 mapOrigin, float tile, int countX, int countZ, string folder, TextAsset coarseGround,
            List<GateSiteData> gateSites, bool town, Vector3 townAt, float townReach, List<RoadData> roadList, List<LandmarkData> landmarkList,
            float sea, float nearCell, float farCell, List<BuildingData> buildingList = null, List<BridgeData> bridgeList = null, List<RoadData> streetList = null,
            List<SettlementData> settlementList = null)
        {
            settlements = settlementList ?? new List<SettlementData>();
            streets = streetList ?? new List<RoadData>();
            bridges = bridgeList ?? new List<BridgeData>();
            buildings = buildingList ?? new List<BuildingData>();
            _buildingCells = null;
            origin = mapOrigin;
            tileSize = tile;
            tilesX = countX;
            tilesZ = countZ;
            tileFolder = folder;
            coarse = coarseGround;
            gates = gateSites ?? new List<GateSiteData>();
            hasTown = town;
            townCentre = townAt;
            townRadius = townReach;
            roads = roadList ?? new List<RoadData>();
            _roadLines = null;
            _roadBounds = null;
            landmarks = landmarkList ?? new List<LandmarkData>();
            seaLevel = sea;
            meshCellSize = nearCell;
            farMeshCellSize = farCell;
        }
    }
}
