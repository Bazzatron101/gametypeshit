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
            [Tooltip("What it is in a layout (its kind's role, ticket 84): house, inn, smithy, stall…")] public string role;
            [Tooltip("The settlement it belongs to, by label (tickets 171, 172); empty for none")] public string settlement;
            [Tooltip("Its name within its settlement, the same at every bake while the place keeps it: its role and a count (smithy, stall-2) (ticket 172)")] public string key;

            /// <summary>A business's shop id (ticket 172): its settlement and key.</summary>
            public string ShopId => string.IsNullOrEmpty(settlement) || string.IsNullOrEmpty(key) ? null : settlement + "/" + key;
        }

        /// <summary>Where a herd of wild animals lives (ticket 171), planned by the bake from the land.</summary>
        [Serializable]
        public sealed class WildSiteData
        {
            public Vector3 position;
            [Tooltip("pasture, woods, fields, hills or coast")] public string habitat;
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
        [SerializeField, Tooltip("Where herds of wild animals live (ticket 171), from the bake")] private List<WildSiteData> wildSites = new List<WildSiteData>();

        [Header("Life in the land (ticket 171)")]
        [SerializeField, Min(0), Tooltip("Monsters each gate keeps round its entrance")] private int leakCount = 5;
        [SerializeField, Min(1f), Tooltip("How far from a gate's entrance its monsters appear, in metres")] private float leakRadius = 16f;
        [SerializeField, Min(1f), Tooltip("A gate's monsters chase players only within this many metres of it")] private float leakLeash = 45f;
        [SerializeField, Min(1f), Tooltip("Seconds after one is killed before the gate leaks another")] private float leakRespawnSeconds = 60f;
        [SerializeField, Min(0), Tooltip("Roaming packs out at once in each region")] private int packsPerRegion = 2;
        [SerializeField, Min(0)] private int packSize = 3;
        [SerializeField, Min(1f), Tooltip("A pack chases players only within this many metres of where it roams")] private float packLeash = 40f;
        [SerializeField, Min(1f), Tooltip("Seconds after a pack is killed before another comes, elsewhere in the region")] private float packRespawnSeconds = 240f;
        [SerializeField, Min(1f)] private float packWanderRadius = 90f;
        [SerializeField, Min(1f)] private float packWanderSeconds = 25f;
        [SerializeField, Min(50f), Tooltip("The spacing of the places packs roam from, in metres")] private float packSiteSpacing = 320f;
        [SerializeField, Min(0f), Tooltip("Metres a pack keeps from a settlement's edge")] private float packTownMargin = 80f;
        [SerializeField, Min(0f), Tooltip("Metres a pack keeps from a gate's entrance")] private float packGateClearance = 80f;
        [SerializeField, Min(1f), Tooltip("Seconds after a wild animal is killed before its herd has another")] private float wildRespawnSeconds = 150f;
        [SerializeField, Min(1f), Tooltip("How far from its site a wild animal wanders, in metres")] private float wildWanderRadius = 25f;
        [SerializeField, Min(0.5f)] private float grazeSecondsMin = 12f;
        [SerializeField, Min(0.5f)] private float grazeSecondsMax = 30f;

        [Header("Rules")]
        [SerializeField] private List<string> startingRegions = new List<string> { "greenmarch" };
        [SerializeField, Min(0.5f)] private float entranceRadius = 3f;
        [SerializeField, Min(1f)] private float findRadius = 20f;
        [SerializeField, Range(0, 100)] private int unopenedRegionXpPercent = 25;

        [Header("Shown ground (built from the baked ground as tiles load)")]
        [SerializeField, Min(0.5f), Tooltip("Cell size close up, in metres (ticket 173: 1 m)")] private float meshCellSize = 1f;
        [SerializeField, Min(0.5f), Tooltip("Cell size in the middle ring, in metres")] private float midMeshCellSize = 2f;
        [SerializeField, Min(1f), Tooltip("Cell size of a loaded tile far off, in metres (ticket 173: 4 m)")] private float farMeshCellSize = 4f;
        [SerializeField, Min(1f), Tooltip("Cell size of a tile not loaded at all (drawn from the coarse map, out to the horizon), in metres")] private float horizonMeshCellSize = 16f;
        [SerializeField, Min(0f), Tooltip("A loaded tile this close to the camera is drawn at the close-up cell size, in metres")] private float nearRing = 150f;
        [SerializeField, Min(0f), Tooltip("A loaded tile this close is drawn at the middle cell size; further, at the far one")] private float midRing = 350f;
        [SerializeField, Tooltip("The close-up cell size on Low, Medium and High: Low may keep a coarser one (ticket 173)")] private float[] nearCellByLevel = { 2f, 1f, 1f };
        [SerializeField] private float seaLevel = 4f;
        [SerializeField, Min(0f), Tooltip("Ground this far above the sea is drawn as sand")] private float sandAboveSea = 1.2f;

        [NonSerialized] private SegmentGrid _roadGrid;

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
        public IReadOnlyList<WildSiteData> WildSites => wildSites;

        /// <summary>For the bake (ticket 171).</summary>
        public void SetWildSites(List<WildSiteData> sites) => wildSites = sites ?? new List<WildSiteData>();
        public IReadOnlyList<BuildingData> Buildings => buildings;
        public float MeshCellSize => meshCellSize;
        public float MidMeshCellSize => midMeshCellSize;
        public float FarMeshCellSize => farMeshCellSize;
        public float HorizonMeshCellSize => horizonMeshCellSize;
        public float NearRing => nearRing;
        public float MidRing => midRing;

        /// <summary>
        /// The cell size a loaded tile is drawn at, <paramref name="distance"/> metres from the camera (0 inside it), at graphics level
        /// <paramref name="level"/> (0 Low, 1 Medium, 2 High): close up, the middle ring, or far (ticket 173).
        /// </summary>
        public float CellForDistance(float distance, int level)
        {
            var near = Mathf.Max(meshCellSize, EnvironmentAsset.ForLevel(nearCellByLevel, level, meshCellSize));
            if (distance <= nearRing) return near;
            if (distance <= midRing) return Mathf.Max(near, midMeshCellSize);
            return Mathf.Max(near, farMeshCellSize);
        }

        /// <summary>For editor tooling (ticket 173): the shown ground's detail.</summary>
        public void SetGroundDetail(float near, float mid, float far, float horizon, float nearReach, float midReach)
        {
            meshCellSize = near;
            midMeshCellSize = mid;
            farMeshCellSize = far;
            horizonMeshCellSize = horizon;
            nearRing = nearReach;
            midRing = midReach;
        }
        public float SeaLevel => seaLevel;
        public float SandAboveSea => sandAboveSea;

        /// <summary>True once the bake has written tiles for this world.</summary>
        public bool IsBaked => coarse != null && !string.IsNullOrEmpty(tileFolder);

        /// <summary>How far (x, z) is outside the nearest road's width: 0 or less on a road, infinity with none within <see cref="RoadReach"/>. Safe off the main thread once called once on it.</summary>
        public float DistanceToRoad(float x, float z)
        {
            // Only the road segments near (x, z): Sicily's roads have about 22,000 points (ticket 124). Streets are drawn as road too.
            _roadGrid ??= new SegmentGrid(roads.Concat(streets ?? new List<RoadData>()).Where(r => r != null && r.points.Count > 0)
                .Select(r => ((IReadOnlyList<Vector2>)r.points.ConvertAll(q => new Vector2(q.x, q.z)), r.halfWidth, RoadReach)));
            return _roadGrid.DistanceToEdge(new Vector2(x, z));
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
            // Life in the land (ticket 171).
            overworld.LeakCount = leakCount;
            overworld.LeakRadius = leakRadius;
            overworld.LeakLeash = leakLeash;
            overworld.LeakRespawnSeconds = leakRespawnSeconds;
            overworld.Packs = new RoamingPacksDefinition
            {
                PacksPerRegion = packsPerRegion, PackSize = packSize, Leash = packLeash, RespawnSeconds = packRespawnSeconds, WanderRadius = packWanderRadius,
                WanderSeconds = packWanderSeconds, SiteSpacing = packSiteSpacing, TownMargin = packTownMargin, GateClearance = packGateClearance,
            };
            overworld.Wildlife = new WildlifeDefinition
            {
                RespawnSeconds = wildRespawnSeconds, WanderRadius = wildWanderRadius, GrazeSecondsMin = grazeSecondsMin, GrazeSecondsMax = Mathf.Max(grazeSecondsMin, grazeSecondsMax),
            };
            foreach (var site in wildSites ?? new List<WildSiteData>())
                if (site != null && !string.IsNullOrEmpty(site.habitat))
                    overworld.WildSites.Add(new WildSite { Position = new Vec3(site.position.x, site.position.y, site.position.z), Habitat = site.habitat });
            overworld.Towns.AddRange(TownLayouts.Build(this));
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
            config.Shops = PlaceBusinesses(config.Shops);
            if (hasTown && config.Hub != null) config.Hub.Centre = new Vec3(townCentre.x, 0f, townCentre.z);
        }

        /// <summary>
        /// Each business's shop (ticket 172) stands at its building's counter, where its customers stand, and a market stall's in front of the
        /// stall; it is found by its id (the settlement and the building's key). A business whose building this world does not have is left out.
        /// </summary>
        public IReadOnlyList<ShopDefinition> PlaceBusinesses(IReadOnlyList<ShopDefinition> shops)
        {
            if (shops == null) return null;
            var byId = new Dictionary<string, BuildingData>(StringComparer.Ordinal);
            foreach (var b in buildings) if (b?.ShopId != null && !byId.ContainsKey(b.ShopId)) byId[b.ShopId] = b;
            var placed = new List<ShopDefinition>();
            foreach (var shop in shops)
            {
                if (shop == null || !shop.Business) { placed.Add(shop); continue; }
                if (!byId.TryGetValue(shop.Id, out var b)) continue;
                var at = CustomerSpot(b);
                var copy = new ShopDefinition
                {
                    Id = shop.Id, Name = shop.Name, Position = new Vec3(at.x, b.position.y, at.y), Radius = Mathf.Max(shop.Radius, 2.2f), SellPercent = shop.SellPercent,
                    Repairs = shop.Repairs, Business = true, BuyPercent = shop.BuyPercent, OpensHour = shop.OpensHour, ClosesHour = shop.ClosesHour,
                };
                copy.Stock.AddRange(shop.Stock);
                copy.Wares.AddRange(shop.Wares);
                placed.Add(copy);
            }
            return placed;
        }

        /// <summary>Where a business's customers stand (ticket 172): in front of its counter inside, or of its stall.</summary>
        public static Vector2 CustomerSpot(BuildingData b)
        {
            if (b.role == TownProps.Stall) return Interiors.ToWorld(b, new Vector2(0f, b.footprint.y / 2f + 0.9f));
            var plan = Interiors.PlanFor(b.role, SettlementTrade.Auto, b.footprint, Interiors.IdOf(b));
            return Interiors.ToWorld(b, plan.HasCounter ? plan.Customer : plan.Inside);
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
            _roadGrid = null;
            landmarks = landmarkList ?? new List<LandmarkData>();
            seaLevel = sea;
            meshCellSize = nearCell;
            farMeshCellSize = farCell;
        }
    }
}
