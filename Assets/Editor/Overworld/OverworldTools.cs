using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HunterSystem.Game;
using HunterSystem.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The overworld terrain pipeline (ticket 39), for the open scene's <see cref="OverworldScene"/>:
    /// <list type="bullet">
    /// <item><b>Generate</b> makes or refreshes one Unity Terrain per tile from the source's heights. Sculpting
    /// done on the tiles since the last generation is kept: each tile remembers what was last generated
    /// (Tile_x_z.base.bytes beside its terrain data), and the difference is laid on the new heights. Painted
    /// climbable faces (the terrain's second layer) are kept too.</item>
    /// <item><b>Bake</b> reads the tiles into the simulation's ground (heights and kinds: too steep is blocked,
    /// under the sea is water, painted climbable faces are climbable) and every <see cref="OverworldMarker"/>
    /// into the overworld asset. The ground players see is built from that same bake when the scene loads.</item>
    /// </list>
    /// </summary>
    public static class OverworldTools
    {
        private const string TerrainRootName = "Overworld Terrain (edit)";

        [MenuItem("Hunter System/Overworld/Generate Terrain Tiles")]
        public static void GenerateFromMenu() => Generate(SceneOverworld(), SceneSource());

        [MenuItem("Hunter System/Overworld/Bake")]
        public static void BakeFromMenu() => Bake(SceneOverworld(), SceneSource());

        /// <summary>
        /// For batch mode: opens the scene named by -scene (default the test patch), bakes it and saves it. Unlike a
        /// rebuild it leaves the game content alone. Unity -batchmode -quit -executeMethod HunterSystem.Editor.OverworldTools.BakeSceneBatch -scene Assets/Scenes/OverworldPatch.unity
        /// </summary>
        public static void BakeSceneBatch()
        {
            var args = Environment.GetCommandLineArgs();
            var at = Array.IndexOf(args, "-scene");
            var path = at >= 0 && at + 1 < args.Length ? args[at + 1] : GreyboxSceneBuilder.OverworldPatchScenePath;
            var opened = EditorSceneManager.OpenScene(path);
            Bake(SceneOverworld(), SceneSource());
            EditorSceneManager.SaveScene(opened);
        }

        private static OverworldScene SceneOverworld()
        {
            var scene = Object.FindAnyObjectByType<OverworldScene>();
            if (scene == null) throw new System.InvalidOperationException("The open scene has no OverworldScene.");
            return scene;
        }

        private static OverworldSourceAsset SceneSource()
        {
            var source = SceneOverworld().Source as OverworldSourceAsset;
            if (source == null) throw new System.InvalidOperationException("The OverworldScene has no OverworldSourceAsset as its source.");
            return source;
        }

        // --- Generate --------------------------------------------------------------------------------

        public static Terrain[,] Generate(OverworldScene scene, OverworldSourceAsset source)
        {
            source.heights.Refresh();
            EnsureFolders(source.TerrainFolder);
            var root = GameObject.Find(TerrainRootName) ?? new GameObject(TerrainRootName);
            root.tag = "EditorOnly"; // the editing surface never goes into a build
            root.transform.SetParent(scene.transform, false);
            var layers = TerrainLayers(source.TerrainFolder);
            var material = TerrainMaterial(source.TerrainFolder);

            var res = source.heightmapResolution;
            var terrains = new Terrain[source.tilesX, source.tilesZ];
            for (var j = 0; j < source.tilesZ; j++)
            for (var i = 0; i < source.tilesX; i++)
            {
                if (source.bakeFromRecipe && !source.sculptTiles.Contains(new Vector2Int(i, j))) continue; // a big map: only the tiles chosen for sculpting
                var dataPath = $"{source.TerrainFolder}/Tile_{i}_{j}.asset";
                var basePath = $"{source.TerrainFolder}/Tile_{i}_{j}.base.bytes";
                var data = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
                var existed = data != null && data.heightmapResolution == res;
                if (data == null)
                {
                    data = new TerrainData();
                    AssetDatabase.CreateAsset(data, dataPath);
                }
                if (!existed) data.heightmapResolution = res;
                data.size = new Vector3(source.tileSize, source.maxHeight, source.tileSize);
                data.alphamapResolution = source.CellsPerTile;
                data.terrainLayers = layers;

                var minX = source.origin.x + i * source.tileSize;
                var minZ = source.origin.y + j * source.tileSize;
                var step = source.tileSize / source.CellsPerTile;
                var generated = new float[res * res];
                for (var z = 0; z < res; z++)
                for (var x = 0; x < res; x++)
                    generated[z * res + x] = source.heights.Sample(minX + x * step, minZ + z * step, source.origin, source.AreaSize) / source.maxHeight;

                var current = existed ? Flatten(data.GetHeights(0, 0, res, res)) : null;
                var lastGenerated = existed && File.Exists(basePath) ? ReadFloats(basePath, res * res) : null;
                data.SetHeights(0, 0, Unflatten(GroundBake.KeepHandEdits(current, lastGenerated, generated, 0f, 1f), res));
                WriteFloats(basePath, generated);

                // Climbable faces: the second layer. Stamps add to whatever was painted by hand.
                var cells = source.CellsPerTile;
                var painted = existed && data.alphamapLayers == 2 ? data.GetAlphamaps(0, 0, cells, cells) : null;
                var alpha = new float[cells, cells, 2];
                for (var z = 0; z < cells; z++)
                for (var x = 0; x < cells; x++)
                {
                    var climb = source.heights.IsClimbable(minX + (x + 0.5f) * step, minZ + (z + 0.5f) * step) ? 1f : 0f;
                    if (painted != null) climb = Mathf.Max(climb, painted[z, x, 1]);
                    alpha[z, x, 0] = 1f - climb;
                    alpha[z, x, 1] = climb;
                }
                data.SetAlphamaps(0, 0, alpha);
                EditorUtility.SetDirty(data);

                var name = $"Tile {i},{j}";
                var found = root.transform.Find(name);
                var tileObject = found != null ? found.gameObject : null;
                if (tileObject == null)
                {
                    tileObject = Terrain.CreateTerrainGameObject(data);
                    tileObject.name = name;
                    tileObject.transform.SetParent(root.transform, false);
                }
                tileObject.tag = "EditorOnly";
                tileObject.transform.position = new Vector3(minX, 0f, minZ);
                var terrain = tileObject.GetComponent<Terrain>();
                terrain.terrainData = data;
                var collider = tileObject.GetComponent<TerrainCollider>();
                if (collider != null) collider.terrainData = data;
                if (material != null) terrain.materialTemplate = material;
                terrains[i, j] = terrain;
            }

            for (var j = 0; j < source.tilesZ; j++)
            for (var i = 0; i < source.tilesX; i++)
                terrains[i, j].SetNeighbors(
                    i > 0 ? terrains[i - 1, j] : null, j < source.tilesZ - 1 ? terrains[i, j + 1] : null,
                    i < source.tilesX - 1 ? terrains[i + 1, j] : null, j > 0 ? terrains[i, j - 1] : null);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene.gameObject.scene);
            return terrains;
        }

        // --- Bake ------------------------------------------------------------------------------------

        public static OverworldAsset Bake(OverworldScene scene, OverworldSourceAsset source)
        {
            // A scene made before ticket 49 is given the environment, so it is dressed once baked.
            if (scene.Environment == null && AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath) is { } environment)
            {
                scene.SetEnvironment(environment);
                EditorUtility.SetDirty(scene);
                EditorSceneManager.MarkSceneDirty(scene.gameObject.scene);
            }
            source.heights.Refresh();
            if (source.bakeFromRecipe) return BakeFromRecipe(source);
            var root = GameObject.Find(TerrainRootName) ?? throw new System.InvalidOperationException("Generate the terrain tiles first.");
            var cellsPerTile = source.CellsPerTile;
            var columns = source.tilesX * cellsPerTile;
            var rows = source.tilesZ * cellsPerTile;
            var cellSize = source.tileSize / cellsPerTile;
            var heights = new float[(columns + 1) * (rows + 1)];
            var climbable = new bool[columns * rows];

            for (var j = 0; j < source.tilesZ; j++)
            for (var i = 0; i < source.tilesX; i++)
            {
                var tileTransform = root.transform.Find($"Tile {i},{j}");
                var terrain = tileTransform != null ? tileTransform.GetComponent<Terrain>() : null;
                var data = terrain != null ? terrain.terrainData : null;
                if (data == null) throw new System.InvalidOperationException($"Tile {i},{j} is missing: generate the terrain tiles first.");
                var tileHeights = data.GetHeights(0, 0, cellsPerTile + 1, cellsPerTile + 1);
                for (var z = 0; z <= cellsPerTile; z++)
                for (var x = 0; x <= cellsPerTile; x++)
                    heights[(j * cellsPerTile + z) * (columns + 1) + i * cellsPerTile + x] = tileHeights[z, x] * source.maxHeight;
                if (data.alphamapLayers < 2) continue;
                var alpha = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
                for (var z = 0; z < cellsPerTile; z++)
                for (var x = 0; x < cellsPerTile; x++)
                {
                    var ax = Mathf.Min(x * data.alphamapWidth / cellsPerTile, data.alphamapWidth - 1);
                    var az = Mathf.Min(z * data.alphamapHeight / cellsPerTile, data.alphamapHeight - 1);
                    climbable[(j * cellsPerTile + z) * columns + i * cellsPerTile + x] = alpha[az, ax, 1] > 0.5f;
                }
            }

            // Rivers and lakes from the painted water map are water even above sea level; a road over one is a bridge or ford.
            var areaMin = source.origin;
            var areaSize = source.AreaSize;
            var kinds = GroundBake.Classify(heights, columns, rows, cellSize, source.rules, (c, r) => climbable[r * columns + c],
                (c, r) => source.heights.IsPaintedWater(areaMin.x + (c + 0.5f) * cellSize, areaMin.y + (r + 0.5f) * cellSize, areaMin, areaSize));
            var ground = new HeightmapGround(source.origin.x, source.origin.y, cellSize, columns, rows, heights, kinds);

            // Towns and villages get their buildings (ticket 49), and nobody walks through them: their footprints are blocked.
            var towns = PlanTowns(source, (x, z) => ground.HeightAt(new Vec3(x, 0f, z)), (x, z) => ground.KindAt(new Vec3(x, 0f, z)) == GroundKind.Walkable,
                (x, z) => ground.KindAt(new Vec3(x, 0f, z)) == GroundKind.Water);
            var buildings = towns.Buildings;
            // Floors levelled and the ground classified again with them (ticket 172), then walls, doors and furniture written in.
            var plans = InteriorPlans(buildings);
            LevelFloors(heights, columns + 1, source.origin.x, source.origin.y, cellSize, buildings, plans, rows + 1);
            kinds = GroundBake.Classify(heights, columns, rows, cellSize, source.rules, (c, r) => climbable[r * columns + c],
                (c, r) => source.heights.IsPaintedWater(areaMin.x + (c + 0.5f) * cellSize, areaMin.y + (r + 0.5f) * cellSize, areaMin, areaSize));
            BlockBuildings(kinds, columns, rows, source.origin.x, source.origin.y, cellSize, buildings, plans);
            ground = new HeightmapGround(source.origin.x, source.origin.y, cellSize, columns, rows, heights, kinds);

            // One file per tile, streamed in as players move (ticket 40, ADR 0020); each holds its own edge samples.
            EnsureFolders(source.TileFolderAsset);
            foreach (var old in Directory.GetFiles(source.TileFolderAsset, "tile_*.bytes")) File.Delete(old);
            for (var j = 0; j < source.tilesZ; j++)
            for (var i = 0; i < source.tilesX; i++)
            {
                var tileHeights = new float[(cellsPerTile + 1) * (cellsPerTile + 1)];
                var tileKinds = new GroundKind[cellsPerTile * cellsPerTile];
                for (var z = 0; z <= cellsPerTile; z++)
                for (var x = 0; x <= cellsPerTile; x++)
                {
                    tileHeights[z * (cellsPerTile + 1) + x] = heights[(j * cellsPerTile + z) * (columns + 1) + i * cellsPerTile + x];
                    if (x < cellsPerTile && z < cellsPerTile) tileKinds[z * cellsPerTile + x] = kinds[(j * cellsPerTile + z) * columns + i * cellsPerTile + x];
                }
                File.WriteAllBytes($"{source.TileFolderAsset}/{OverworldAsset.TileFileName(new TileCoord(i, j))}",
                    GroundBake.Encode(source.origin.x + i * source.tileSize, source.origin.y + j * source.tileSize, cellSize, cellsPerTile, cellsPerTile, tileHeights, tileKinds));
            }

            // The coarse map: the whole world at the far facet size, always loaded.
            var coarseColumns = Mathf.Max(1, Mathf.CeilToInt(source.AreaSize.x / source.coarseCellSize));
            var coarseCellX = source.AreaSize.x / coarseColumns; // square cells: the rows may reach a little past a non-square map
            var coarseRows = Mathf.Max(1, Mathf.CeilToInt(source.AreaSize.y / coarseCellX - 1e-3f));
            var coarseHeights = new float[(coarseColumns + 1) * (coarseRows + 1)];
            var coarseKinds = new GroundKind[coarseColumns * coarseRows];
            for (var z = 0; z <= coarseRows; z++)
            for (var x = 0; x <= coarseColumns; x++)
            {
                var px = source.origin.x + x * coarseCellX;
                var pz = source.origin.y + z * coarseCellX;
                coarseHeights[z * (coarseColumns + 1) + x] = ground.HeightAt(new Vec3(px, 0f, pz));
                if (x < coarseColumns && z < coarseRows)
                    coarseKinds[z * coarseColumns + x] = ground.KindAt(new Vec3(px + coarseCellX / 2f, 0f, pz + coarseCellX / 2f));
            }
            EnsureFolders("Assets/Data/Overworld");
            File.WriteAllBytes(source.CoarsePath, GroundBake.Encode(source.origin.x, source.origin.y, coarseCellX, coarseColumns, coarseRows, coarseHeights, coarseKinds));
            if (File.Exists(source.OldGroundPath)) AssetDatabase.DeleteAsset(source.OldGroundPath); // ticket 39's one file for everything
            AssetDatabase.Refresh();
            var coarseAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(source.CoarsePath);

            var asset = WriteOverworldAsset(source, coarseAsset, p => OnGround(ground, p), towns, out var gateCount, out var roadCount);
            Debug.Log($"Baked {source.outputName}: {columns} × {rows} cells of {cellSize:0.###} m, {gateCount} gates, {roadCount} roads, " +
                      $"{kinds.Count(k => k == GroundKind.Blocked)} blocked, {kinds.Count(k => k == GroundKind.Water)} water, {kinds.Count(k => k == GroundKind.Climbable)} climbable cells.");
            return asset;
        }

        private static Vector3 OnGround(IGround ground, Vector3 p) => new Vector3(p.x, ground.HeightAt(new Vec3(p.x, 0f, p.z)), p.z);

        // --- Bake from the recipe (big maps, ticket 45) ------------------------------------------------

        /// <summary>
        /// Bakes a big map tile by tile straight from the recipe, with no Unity Terrain for the whole area: each
        /// tile's heights are sampled from the heights recipe (or read from its Terrain, for a tile chosen for
        /// sculpting), classified (steep, sea, painted rivers and lakes, climbable stamps) and written to its
        /// streamed file. The coarse map is sampled from the recipe too. Memory stays at one tile.
        /// </summary>
        public static OverworldAsset BakeFromRecipe(OverworldSourceAsset source)
        {
            var clock = Stopwatch.StartNew();
            var heights = source.heights;
            heights.Refresh();
            var cellsPerTile = source.CellsPerTile;
            var cellSize = source.tileSize / cellsPerTile;
            var areaMin = source.origin;
            var areaSize = source.AreaSize;
            var interactive = !Application.isBatchMode;

            // Towns and villages get their buildings (ticket 49), planned on the recipe's ground; each tile blocks the footprints on it.
            var step = Stopwatch.StartNew();
            var dryAbove = source.rules.seaLevel + 1.5f;
            var towns = PlanTowns(source, (x, z) => heights.Sample(x, z, areaMin, areaSize),
                (x, z) => heights.Sample(x, z, areaMin, areaSize) >= dryAbove && !heights.IsPaintedWater(x, z, areaMin, areaSize),
                (x, z) => heights.Sample(x, z, areaMin, areaSize) < source.rules.seaLevel || heights.IsPaintedWater(x, z, areaMin, areaSize));
            var buildings = towns.Buildings;
            var townSeconds = step.Elapsed.TotalSeconds;

            step.Restart();
            EnsureFolders(source.TileFolderAsset);
            foreach (var old in Directory.GetFiles(source.TileFolderAsset, "tile_*.bytes")) File.Delete(old);
            var folder = source.TileFolderAsset;
            var tiles = BakeTiles(source, buildings, Environment.ProcessorCount, interactive,
                (tile, bytes) => File.WriteAllBytes($"{folder}/{OverworldAsset.TileFileName(tile)}", bytes));
            var deepSea = tiles.DeepSea;
            long blocked = tiles.Blocked, water = tiles.Water, climbable = tiles.Climbable, sculpted = tiles.Sculpted;
            var baked = tiles.Baked;
            var total = source.tilesX * source.tilesZ;
            var tileSeconds = step.Elapsed.TotalSeconds;

            // The coarse map, sampled from the recipe at the far facet size.
            step.Restart();
            var coarseColumns = Mathf.Max(1, Mathf.CeilToInt(areaSize.x / source.coarseCellSize));
            var coarseCell = areaSize.x / coarseColumns;
            var coarseRows = Mathf.Max(1, Mathf.CeilToInt(areaSize.y / coarseCell - 1e-3f));
            var coarseHeights = new float[(coarseColumns + 1) * (coarseRows + 1)];
            for (var z = 0; z <= coarseRows; z++)
            for (var x = 0; x <= coarseColumns; x++)
                coarseHeights[z * (coarseColumns + 1) + x] = Mathf.Clamp(heights.Sample(areaMin.x + x * coarseCell, areaMin.y + z * coarseCell, areaMin, areaSize), 0f, source.maxHeight);
            var coarseKinds = GroundBake.Classify(coarseHeights, coarseColumns, coarseRows, coarseCell, source.rules, null,
                (c, r) => heights.IsPaintedWater(areaMin.x + (c + 0.5f) * coarseCell, areaMin.y + (r + 0.5f) * coarseCell, areaMin, areaSize));
            EnsureFolders("Assets/Data/Overworld");
            File.WriteAllBytes(source.CoarsePath, GroundBake.Encode(areaMin.x, areaMin.y, coarseCell, coarseColumns, coarseRows, coarseHeights, coarseKinds));
            AssetDatabase.Refresh();
            var coarseAsset = AssetDatabase.LoadAssetAtPath<TextAsset>(source.CoarsePath);

            var coarseSeconds = step.Elapsed.TotalSeconds;

            step.Restart();
            Vector3 OnRecipe(Vector3 p) => new Vector3(p.x, heights.Sample(p.x, p.z, areaMin, areaSize), p.z);
            var asset = WriteOverworldAsset(source, coarseAsset, OnRecipe, towns, out var gateCount, out var roadCount);
            asset.SetDeepSeaTiles(deepSea); // (ticket 126)
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log($"Baked {source.outputName} from its recipe in {clock.Elapsed.TotalSeconds:0.0} s: {baked} of {total} tiles ({deepSea.Count} deep sea, not baked; {sculpted} sculpted), " +
                      $"{gateCount} gates, {roadCount} roads, {buildings.Count} buildings, {blocked} blocked, {water} water, {climbable} climbable cells.");
            Debug.Log($"Bake timing (ticket 153): towns {townSeconds:0.0} s, tiles {tileSeconds:0.0} s on {Environment.ProcessorCount} threads, " +
                      $"coarse map {coarseSeconds:0.0} s, the asset {step.Elapsed.TotalSeconds:0.0} s.");
            return asset;
        }

        /// <summary>What <see cref="BakeTiles"/> made: the tiles left out as deep sea (in row order) and the counts.</summary>
        public sealed class TileBakeResult
        {
            public List<TileCoord> DeepSea = new List<TileCoord>();
            public int Baked;
            public long Blocked, Water, Climbable, Sculpted;
        }

        /// <summary>
        /// Every tile of <paramref name="source"/>'s map baked to its file's bytes and handed to <paramref name="write"/> (from any thread), on up
        /// to <paramref name="threads"/> threads at once (ticket 153: the tiles took most of an hour on one core). A tile's bytes depend on that
        /// tile alone, so one thread or many give the same files. Tiles sculpted in Unity's Terrain are read on the main thread first; the
        /// recipe's <see cref="HeightSource"/> is read from many. <paramref name="only"/> limits it to some tiles (tests).
        /// </summary>
        public static TileBakeResult BakeTiles(OverworldSourceAsset source, IReadOnlyList<OverworldAsset.BuildingData> buildings, int threads, bool showProgress,
            Action<TileCoord, byte[]> write, ICollection<TileCoord> only = null)
        {
            var heights = source.heights;
            var cellsPerTile = source.CellsPerTile;
            var cellSize = source.tileSize / cellsPerTile;
            var areaMin = source.origin;
            var areaSize = source.AreaSize;
            var stride = cellsPerTile + 1;
            var result = new TileBakeResult();
            heights.Sample(areaMin.x, areaMin.y, areaMin, areaSize); // prepared here, on the main thread, before any other thread reads it
            var plans = InteriorPlans(buildings); // ticket 172: every inside, laid out once here

            // Tiles sculpted in the editor (ticket 39) come from their Terrain, which only the main thread may read.
            var sculptedTiles = new Dictionary<TileCoord, (float[] heights, bool[] climb)>();
            var root = GameObject.Find(TerrainRootName);
            if (root != null)
                for (var j = 0; j < source.tilesZ; j++)
                for (var i = 0; i < source.tilesX; i++)
                {
                    var data = root.transform.Find($"Tile {i},{j}")?.GetComponent<Terrain>()?.terrainData;
                    if (data == null || data.heightmapResolution != stride || (only != null && !only.Contains(new TileCoord(i, j)))) continue;
                    var grid = data.GetHeights(0, 0, stride, stride);
                    var h = new float[stride * stride];
                    for (var z = 0; z < stride; z++)
                    for (var x = 0; x < stride; x++)
                        h[z * stride + x] = grid[z, x] * source.maxHeight;
                    var alpha = data.alphamapLayers >= 2 ? data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight) : null;
                    var climb = new bool[cellsPerTile * cellsPerTile];
                    for (var z = 0; z < cellsPerTile; z++)
                    for (var x = 0; x < cellsPerTile; x++)
                        climb[z * cellsPerTile + x] = alpha != null &&
                            alpha[Mathf.Min(z * data.alphamapHeight / cellsPerTile, data.alphamapHeight - 1), Mathf.Min(x * data.alphamapWidth / cellsPerTile, data.alphamapWidth - 1), 1] > 0.5f;
                    sculptedTiles[new TileCoord(i, j)] = (h, climb);
                }

            var order = new List<TileCoord>();
            for (var j = 0; j < source.tilesZ; j++)
            for (var i = 0; i < source.tilesX; i++)
                if (only == null || only.Contains(new TileCoord(i, j))) order.Add(new TileCoord(i, j));
            var deep = new bool[order.Count];
            var done = 0;
            long blocked = 0, water = 0, climbable = 0;
            var baked = 0;

            void BakeOne(int n, float[] tileHeights, bool[] tileClimb)
            {
                var tile = order[n];
                var minX = areaMin.x + tile.X * source.tileSize;
                var minZ = areaMin.y + tile.Z * source.tileSize;
                var isSculpted = sculptedTiles.TryGetValue(tile, out var sculpt);
                if (!isSculpted && IsDeepSea(heights, minX, minZ, source))
                {
                    deep[n] = true;
                    return;
                }
                if (isSculpted)
                {
                    Array.Copy(sculpt.heights, tileHeights, tileHeights.Length);
                    Array.Copy(sculpt.climb, tileClimb, tileClimb.Length);
                }
                else
                {
                    // The recipe's heights with a sample more all round, then the small detail between them (ticket 173).
                    var wide = stride + 2;
                    var extended = new float[wide * wide];
                    for (var z = 0; z < wide; z++)
                    for (var x = 0; x < wide; x++)
                        extended[z * wide + x] = Mathf.Clamp(heights.Sample(minX + (x - 1) * cellSize, minZ + (z - 1) * cellSize, areaMin, areaSize), 0f, source.maxHeight);
                    GroundBake.AddDetail(extended, stride, minX, minZ, cellSize, source.detailAmplitude, source.detailScale, source.slopeDetail, source.bankSoftening,
                        (x, z) => heights.IsPaintedWater(x, z, areaMin, areaSize) || heights.IsPaintedWater(x + 2f, z, areaMin, areaSize) || heights.IsPaintedWater(x - 2f, z, areaMin, areaSize)
                                  || heights.IsPaintedWater(x, z + 2f, areaMin, areaSize) || heights.IsPaintedWater(x, z - 2f, areaMin, areaSize),
                        tileHeights);
                    for (var k = 0; k < tileHeights.Length; k++) tileHeights[k] = Mathf.Clamp(tileHeights[k], 0f, source.maxHeight);
                    for (var z = 0; z < cellsPerTile; z++)
                    for (var x = 0; x < cellsPerTile; x++)
                        tileClimb[z * cellsPerTile + x] = heights.IsClimbable(minX + (x + 0.5f) * cellSize, minZ + (z + 0.5f) * cellSize);
                }
                LevelFloors(tileHeights, stride, minX, minZ, cellSize, buildings, plans); // floors inside the buildings (ticket 172)
                var kinds = GroundBake.Classify(tileHeights, cellsPerTile, cellsPerTile, cellSize, source.rules,
                    (c, r) => tileClimb[r * cellsPerTile + c],
                    (c, r) => heights.IsPaintedWater(minX + (c + 0.5f) * cellSize, minZ + (r + 0.5f) * cellSize, areaMin, areaSize));
                BlockBuildings(kinds, cellsPerTile, cellsPerTile, minX, minZ, cellSize, buildings, plans);
                long b = 0, w = 0, c2 = 0;
                foreach (var k in kinds)
                {
                    if (k == GroundKind.Blocked) b++;
                    else if (k == GroundKind.Water) w++;
                    else if (k == GroundKind.Climbable) c2++;
                }
                Interlocked.Add(ref blocked, b);
                Interlocked.Add(ref water, w);
                Interlocked.Add(ref climbable, c2);
                Interlocked.Increment(ref baked);
                write(tile, GroundBake.Encode(minX, minZ, cellSize, cellsPerTile, cellsPerTile, tileHeights, kinds));
            }

            void RunAll(CancellationToken cancel)
            {
                var options = new ParallelOptions { MaxDegreeOfParallelism = Mathf.Max(1, threads), CancellationToken = cancel };
                Parallel.For(0, order.Count, options,
                    () => (heights: new float[stride * stride], climb: new bool[cellsPerTile * cellsPerTile]), // each thread its own buffers
                    (n, _, buffers) =>
                    {
                        BakeOne(n, buffers.heights, buffers.climb);
                        Interlocked.Increment(ref done);
                        return buffers;
                    },
                    _ => { });
            }

            if (!showProgress) RunAll(CancellationToken.None);
            else
            {
                // The bake runs on worker threads; the main thread keeps the progress bar (a Unity call) and its Cancel button.
                using var cancel = new CancellationTokenSource();
                var work = Task.Run(() => RunAll(cancel.Token));
                try
                {
                    while (!work.Wait(100))
                        if (EditorUtility.DisplayCancelableProgressBar("Baking " + source.outputName, $"Tile {Volatile.Read(ref done)} of {order.Count}", Volatile.Read(ref done) / (float)Mathf.Max(1, order.Count)))
                            cancel.Cancel();
                    work.GetAwaiter().GetResult();
                }
                catch (OperationCanceledException) { throw new OperationCanceledException("Bake cancelled."); }
                finally { EditorUtility.ClearProgressBar(); }
            }

            for (var n = 0; n < order.Count; n++)
                if (deep[n]) result.DeepSea.Add(order[n]);   // in row order, as one thread made it
            result.Baked = baked;
            result.Blocked = blocked;
            result.Water = water;
            result.Climbable = climbable;
            result.Sculpted = sculptedTiles.Count;
            return result;
        }

        /// <summary>Whether a whole tile is open sea (ticket 126): its ground is nowhere above <see cref="OverworldSourceAsset.deepSeaBelow"/>, looked at every 16 m.</summary>
        private static bool IsDeepSea(HeightSource heights, float minX, float minZ, OverworldSourceAsset source)
        {
            const int steps = 16;
            var step = source.tileSize / steps;
            for (var z = 0; z <= steps; z++)
            for (var x = 0; x <= steps; x++)
                if (heights.Sample(minX + x * step, minZ + z * step, source.origin, source.AreaSize) >= source.deepSeaBelow) return false;
            return true;
        }

        /// <summary>The overworld asset from the scene's markers: gates, the town, roads and landmarks, each put on the ground.</summary>
        private static OverworldAsset WriteOverworldAsset(OverworldSourceAsset source, TextAsset coarseAsset, Func<Vector3, Vector3> onGround,
            PlannedTowns towns, out int gateCount, out int roadCount)
        {
            var gates = new List<OverworldAsset.GateSiteData>();
            var roads = new List<OverworldAsset.RoadData>();
            var landmarks = new List<OverworldAsset.LandmarkData>();
            OverworldMarker town = null;
            foreach (var marker in Object.FindObjectsByType<OverworldMarker>(FindObjectsSortMode.InstanceID))
            {
                var at = onGround(marker.transform.position);
                switch (marker.Kind)
                {
                    case OverworldMarkerKind.Gate:
                        if (marker.Gate == null) { Debug.LogWarning($"Gate marker {marker.name} names no gate; skipped.", marker); break; }
                        gates.Add(new OverworldAsset.GateSiteData { gateId = marker.Gate.Id, entrance = at, region = marker.Region, knownFromStart = marker.KnownFromStart });
                        break;
                    case OverworldMarkerKind.Town:
                        town = marker;
                        break;
                    case OverworldMarkerKind.Road:
                        roads.Add(new OverworldAsset.RoadData { halfWidth = marker.Radius, points = marker.RoadPoints().Select(onGround).ToList() });
                        break;
                    case OverworldMarkerKind.Landmark:
                        landmarks.Add(new OverworldAsset.LandmarkData { label = marker.Label, position = at });
                        break;
                    case OverworldMarkerKind.Village: // a village is named on the map like any landmark, with its trade (ticket 85)
                        var settlement = towns.Settlements.FirstOrDefault(t => t.label == marker.Label);
                        landmarks.Add(new OverworldAsset.LandmarkData { label = settlement != null ? settlement.Title : marker.Label, position = at });
                        break;
                }
            }
            gates.Sort((a, b) => string.CompareOrdinal(a.gateId, b.gateId));

            var asset = AssetDatabase.LoadAssetAtPath<OverworldAsset>(source.OverworldPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<OverworldAsset>();
                AssetDatabase.CreateAsset(asset, source.OverworldPath);
            }
            asset.Set(source.origin, source.tileSize, source.tilesX, source.tilesZ, source.TileFolder, coarseAsset,
                gates, town != null, town != null ? onGround(town.transform.position) : Vector3.zero, town != null ? town.Radius : 0f,
                roads, landmarks, source.rules.seaLevel, source.meshCellSize, source.farMeshCellSize, towns.Buildings,
                PlanBridges(source, onGround).Concat(towns.Docks).ToList(), towns.Streets, towns.Settlements); // docks are decks like bridges (ticket 85)
            asset.SetWildSites(towns.WildSites); // ticket 171
            asset.SetGroundDetail(source.meshCellSize, source.midMeshCellSize, source.farMeshCellSize, source.coarseCellSize, source.nearRing, source.midRing); // ticket 173
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            gateCount = gates.Count;
            roadCount = roads.Count;
            return AssetDatabase.LoadAssetAtPath<OverworldAsset>(source.OverworldPath);
        }

        // --- Bridges (developer playtest, 2026-11-17) ------------------------------------------------------

        /// <summary>How high a deck stands over the water it crosses, at least, in metres.</summary>
        public const float BridgeClearance = 4f;

        /// <summary>How far each end of a deck ramps down to its bank, in metres.</summary>
        public const float BridgeRamp = 16f;

        /// <summary>
        /// A deck for every bridge stamp: points every few metres along it, level with its lower bank (ticket 124) and at least
        /// <see cref="BridgeClearance"/> over the water it crosses (the sea, or a river's surface), so it never sags into
        /// a river that runs well below the land (developer playtest, 2026-11-17); the lower bank ramps up to it. The
        /// ground under it is left as it is, so the water flows on under the deck.
        /// </summary>
        public static List<OverworldAsset.BridgeData> PlanBridges(OverworldSourceAsset source, Func<Vector3, Vector3> onGround)
        {
            var result = new List<OverworldAsset.BridgeData>();
            var sea = source.rules.seaLevel;
            foreach (var stamp in source.heights.stamps)
            {
                if (stamp == null || stamp.kind != HeightStampKind.Bridge || stamp.points == null || stamp.points.Count < 2) continue;
                var line = ContinentSetup.Walk(stamp.points, 4f);
                if (line.Count < 2) continue;
                var ground = line.Select(p => onGround(new Vector3(p.x, 0f, p.y)).y).ToList();
                var top = float.NegativeInfinity;
                var wet = new bool[line.Count];
                for (var i = 0; i < line.Count; i++)
                {
                    wet[i] = ground[i] < sea || source.heights.IsPaintedWater(line[i].x, line[i].y, source.origin, source.AreaSize);
                    if (wet[i]) top = Mathf.Max(top, Mathf.Max(ground[i], sea));
                }
                if (float.IsNegativeInfinity(top)) top = ground.Max();
                top += BridgeClearance;
                // Level with the lower of its two banks, if that is higher than the water needs: no dip down into a gorge, and the higher bank's
                // ground falls to the deck. (Level with the higher bank, a bridge between banks 10 m apart in height left its low end too
                // steep to walk, ticket 124.)
                var ends = new[] { 0, line.Count - 1 }.Where(i => !wet[i]).Select(i => ground[i]).ToList();
                if (ends.Count > 0) top = Mathf.Max(top, ends.Min());

                var along = new float[line.Count];
                for (var i = 1; i < line.Count; i++) along[i] = along[i - 1] + Vector2.Distance(line[i - 1], line[i]);
                var length = along[line.Count - 1];
                // Each end ramps down to its bank; an end still over the water (a road that stops there) stays level. A ramp is done by the
                // water's edge, where the deck is at its full height: on a short bridge it is shorter and steeper, never a step (ticket 124).
                var start = wet[0] ? top : ground[0];
                var end = wet[line.Count - 1] ? top : ground[line.Count - 1];
                var firstWet = Array.IndexOf(wet, true);
                var lastWet = Array.LastIndexOf(wet, true);
                var startRamp = firstWet < 0 ? BridgeRamp : Mathf.Clamp(along[firstWet], 0.01f, BridgeRamp);
                var endRamp = lastWet < 0 ? BridgeRamp : Mathf.Clamp(length - along[lastWet], 0.01f, BridgeRamp);
                var points = new List<Vector3>();
                for (var i = 0; i < line.Count; i++)
                {
                    var fromStart = start + (top - start) * Mathf.Clamp01(along[i] / startRamp);
                    var fromEnd = end + (top - end) * Mathf.Clamp01((length - along[i]) / endRamp);
                    var y = wet[i] ? top : Mathf.Max(ground[i], Mathf.Min(top, Mathf.Min(fromStart, fromEnd))); // over the water, always the full height
                    points.Add(new Vector3(line[i].x, y, line[i].y));
                }
                result.Add(new OverworldAsset.BridgeData { label = stamp.label, halfWidth = stamp.radius, points = points });
            }
            return result;
        }

        // --- Buildings (ticket 49) ------------------------------------------------------------------------

        /// <summary>What the bake lays out in and round the towns: buildings, streets, docks, and each place's trade (ticket 85).</summary>
        public sealed class PlannedTowns
        {
            public readonly List<OverworldAsset.BuildingData> Buildings = new List<OverworldAsset.BuildingData>();
            public readonly List<OverworldAsset.RoadData> Streets = new List<OverworldAsset.RoadData>();
            public readonly List<OverworldAsset.BridgeData> Docks = new List<OverworldAsset.BridgeData>();
            public readonly List<OverworldAsset.SettlementData> Settlements = new List<OverworldAsset.SettlementData>();
            public readonly List<OverworldAsset.WildSiteData> WildSites = new List<OverworldAsset.WildSiteData>();
        }

        /// <summary>
        /// Lays out the buildings of the scene's town and villages (<see cref="TownPlanner"/>) from the environment's
        /// building kinds, on the ground given, off the roads and clear of the gate board. None without an environment.
        /// </summary>
        public static List<OverworldAsset.BuildingData> PlanBuildings(OverworldSourceAsset source, Func<float, float, float> heightAt, Func<float, float, bool> buildable) =>
            PlanTowns(source, heightAt, buildable, null).Buildings;

        /// <summary>
        /// Every place's trade (ticket 85), set by hand on its marker or worked out from the land round it (water,
        /// steep ground, forest), and its layout: the style's buildings and the trade's along its streets (ticket 83),
        /// then what the trade puts round it (<see cref="TradeGrounds"/>): stumps, a mine, docks over the water.
        /// </summary>
        public static PlannedTowns PlanTowns(OverworldSourceAsset source, Func<float, float, float> heightAt, Func<float, float, bool> buildable, Func<float, float, bool> isWater)
        {
            var planned = new PlannedTowns();
            var environment = AssetDatabase.LoadAssetAtPath<EnvironmentAsset>(EnvironmentArtSetup.EnvironmentPath);
            if (environment == null || environment.buildings.Length == 0) return planned;
            var kinds = environment.buildings.Where(b => b != null && !string.IsNullOrEmpty(b.id))
                .Select(b => new TownPlanner.Kind(b.id, b.role, b.footprint)).ToList();
            var walkable = new HashSet<string>(environment.buildings.Where(b => b != null && b.walkable).Select(b => b.id));
            var roles = environment.buildings.Where(b => b != null && !string.IsNullOrEmpty(b.id)).GroupBy(b => b.id).ToDictionary(g => g.Key, g => g.First().role);
            isWater ??= (x, z) => heightAt(x, z) < source.rules.seaLevel || source.heights.IsPaintedWater(x, z, source.origin, source.AreaSize);
            var land = new TradeChooser.Land { HeightAt = heightAt, IsWater = isWater, IsForest = environment.IsWoodland };

            var markers = Object.FindObjectsByType<OverworldMarker>(FindObjectsSortMode.InstanceID);
            var roads = markers.Where(m => m.Kind == OverworldMarkerKind.Road)
                .Select(m => (line: m.RoadPoints().Select(p => new Vector2(p.x, p.z)).ToList(), halfWidth: m.Radius)).ToList();
            // How far the planners look for a road: they only ask whether a spot is on one, within half a metre of one, or inside the road
            // clearance, so past that a road might as well be infinitely far. Only the segments near a spot are looked at (ticket 153: looking
            // at all 22,000 of Sicily's road points for every spot made planning the towns take 51 minutes).
            var roadGrid = new SegmentGrid(roads.Select(r => ((IReadOnlyList<Vector2>)r.line, r.halfWidth, Mathf.Max(environment.roadClearance, 0.5f) + 1f)));
            float DistanceToRoad(float x, float z) => roadGrid.DistanceToEdge(new Vector2(x, z));

            var hubGuid = AssetDatabase.FindAssets("t:HubAsset").FirstOrDefault();
            var hubAsset = hubGuid != null ? AssetDatabase.LoadAssetAtPath<HubAsset>(AssetDatabase.GUIDToAssetPath(hubGuid)) : null;
            var hub = hubAsset != null ? hubAsset.ToDefinition() : null;
            var board = hub != null ? new Vector2(hub.BoardOffset.X, hub.BoardOffset.Z) : new Vector2(0f, 7f);

            // Each building is named in its place by its role and a count (ticket 172: a shop's stock is keyed by it), in the order the plan lays them.
            var counts = new Dictionary<string, int>();
            string settlementLabel = null;
            OverworldAsset.BuildingData Stand(TownPlanner.Placement p, float? height, string region)
            {
                roles.TryGetValue(p.Id, out var role);
                var countKey = settlementLabel + "|" + role;
                counts.TryGetValue(countKey, out var n);
                counts[countKey] = ++n;
                return new OverworldAsset.BuildingData
                {
                    // It stands on its lowest corner, so no gap shows underneath on a gentle slope; a boat floats.
                    kindId = p.Id, yaw = p.Yaw, footprint = p.Footprint, region = region, walkable = walkable.Contains(p.Id),
                    position = new Vector3(p.Centre.x, height ?? TownPlanner.Corners(p, 0f).Append(p.Centre).Min(c => heightAt(c.x, c.y)), p.Centre.y),
                    role = role, settlement = settlementLabel, key = n == 1 ? role : $"{role}-{n}",
                };
            }

            foreach (var marker in markers.Where(m => m.Kind == OverworldMarkerKind.Town || m.Kind == OverworldMarkerKind.Village))
            {
                var centre = new Vector2(marker.transform.position.x, marker.transform.position.z);
                var isTown = marker.Kind == OverworldMarkerKind.Town;
                settlementLabel = marker.Label;
                var style = isTown ? TownStyle.GuildTown : marker.Castle ? TownStyle.Castle : TownStyle.Village;
                var trade = marker.Trade;
                var shares = default(TradeChooser.Shares);
                // The guild town lives by the guild; every other place by the land round it, unless set by hand.
                if (trade == SettlementTrade.Auto && !isTown) trade = TradeChooser.Choose(centre, marker.Radius, land, out shares);
                var site = new TownPlanner.Site
                {
                    Centre = centre,
                    Radius = marker.Radius,
                    Style = style,
                    SquareRadius = isTown ? environment.squareRadius * 1.25f : marker.Castle ? Mathf.Max(environment.squareRadius * 0.6f, 12f) : environment.squareRadius * 0.6f, // a keep needs room
                    RoadClearance = environment.roadClearance,
                    Gap = environment.buildingGap,
                    HeightAt = heightAt,
                    Buildable = buildable,
                    Trade = trade,
                    WallRadius = style == TownStyle.Castle || isTown ? CastleWalls.RadiusFor(marker.Radius) : 0f, // a castle is walled (ticket 88), and so is the guild town (ticket 89)
                };
                if (roads.Count > 0) site.DistanceToRoad = DistanceToRoad;
                if (isTown) site.KeepClear.Add((centre + board, 4f));
                var layout = TownPlanner.PlanTown(site, kinds);
                var region = isTown ? "greenmarch" : marker.Region; // its region's look (ticket 84)
                foreach (var p in layout.Buildings) planned.Buildings.Add(Stand(p, null, region));
                foreach (var street in layout.Streets)
                    planned.Streets.Add(new OverworldAsset.RoadData
                    {
                        halfWidth = street.HalfWidth,
                        points = new List<Vector3> { new Vector3(street.From.x, heightAt(street.From.x, street.From.y), street.From.y), new Vector3(street.To.x, heightAt(street.To.x, street.To.y), street.To.y) },
                    });

                // What the trade puts round the place (ticket 85), and docks for any place by the water.
                var grounds = TradeGrounds.Plan(site, trade, kinds, layout, land, source.rules.seaLevel);
                foreach (var piece in grounds.Pieces) planned.Buildings.Add(Stand(piece.Placement, piece.Height, region));

                // The small things that make it lived in (ticket 87): lamps, stalls, crates, signs, fences.
                var round = grounds.Pieces.Select(p => p.Placement).ToList();

                // A castle's curtain wall, towers and gatehouses (ticket 88).
                var walls = CastleWalls.Plan(site, layout, kinds);
                foreach (var piece in walls.Pieces) planned.Buildings.Add(Stand(piece.Placement, piece.Height, region));
                round.AddRange(walls.Pieces.Select(p => p.Placement));

                // Farmland round a village or castle (ticket 86): fields, farmhouses, barns, a mill, fenced pastures.
                var farm = FarmFields.Plan(site, layout, kinds, trade, round);
                foreach (var piece in farm) planned.Buildings.Add(Stand(piece.Placement, piece.Height, region));
                round.AddRange(farm.Select(p => p.Placement));
                foreach (var prop in TownProps.Plan(site, layout, kinds, round)) planned.Buildings.Add(Stand(prop, null, region));
                for (var i = 0; i < grounds.Docks.Count; i++)
                    planned.Docks.Add(new OverworldAsset.BridgeData
                    {
                        label = $"Docks: {marker.Label}" + (i > 0 ? $" {i + 1}" : ""), halfWidth = TradeGrounds.Result.DockHalfWidth, points = grounds.Docks[i],
                    });

                planned.Settlements.Add(new OverworldAsset.SettlementData
                {
                    label = marker.Label, centre = new Vector3(centre.x, heightAt(centre.x, centre.y), centre.y), radius = marker.Radius, style = style, trade = trade,
                });
                if (!isTown)
                    Debug.Log($"Trade: {marker.Label} is {TradeChooser.Describe(trade, style)}" + (marker.Trade == SettlementTrade.Auto ? $" ({shares})" : " (set by hand)") +
                              $"; {grounds.Pieces.Count} pieces round it, {grounds.Docks.Count} docks, {farm.Count(p => FarmFields.IsField(p.Role))} fields.");
            }

            // Herds of wild animals (ticket 171): sites over the whole land, off the roads, named for the ground round them.
            var shyGrid = new SegmentGrid(roads.Select(r => ((IReadOnlyList<Vector2>)r.line, r.halfWidth, WildlifePlanner.RoadShyness + 1f)));
            var area = source.AreaSize;
            planned.WildSites.AddRange(WildlifePlanner.Plan(source.origin, area, area.x > 5000f ? 300f : 120f, 0.4f,
                new WildlifePlanner.Land
                {
                    HeightAt = heightAt, IsWater = isWater, IsForest = environment.IsWoodland, Standable = buildable,
                    NearRoad = (x, z) => shyGrid.DistanceToEdge(new Vector2(x, z)) < WildlifePlanner.RoadShyness,
                },
                planned.Settlements, planned.Buildings));
            return planned;
        }

        /// <summary>
        /// Every enterable building's inside (ticket 172), laid out once on the main thread for the tiles' bake: what blocks is the same for every
        /// trade (a trade's own things in a home are walked past), so the plan needs only the building.
        /// </summary>
        public static Dictionary<OverworldAsset.BuildingData, Interiors.Plan> InteriorPlans(IReadOnlyList<OverworldAsset.BuildingData> buildings)
        {
            var plans = new Dictionary<OverworldAsset.BuildingData, Interiors.Plan>();
            foreach (var b in buildings)
                if (b != null && !b.walkable && Interiors.IsEnterable(b.role))
                    plans[b] = Interiors.PlanFor(b.role, SettlementTrade.Auto, b.footprint, Interiors.IdOf(b));
            return plans;
        }

        /// <summary>
        /// Levels each enterable building's floor (ticket 172): the corner samples inside its footprint go to its floor's height, and those on
        /// the apron in front of its door ease back to the ground, so the way in can be walked. <paramref name="stride"/> samples a row.
        /// </summary>
        public static void LevelFloors(float[] heights, int stride, float minX, float minZ, float cellSize, IReadOnlyList<OverworldAsset.BuildingData> buildings,
            Dictionary<OverworldAsset.BuildingData, Interiors.Plan> plans, int samplesZ = 0)
        {
            if (samplesZ <= 0) samplesZ = stride;
            var maxX = minX + (stride - 1) * cellSize;
            var maxZ = minZ + (samplesZ - 1) * cellSize;
            foreach (var b in buildings)
            {
                if (b == null || !plans.ContainsKey(b)) continue;
                var reach = b.footprint.magnitude / 2f + Interiors.ApronDepth + 1f;
                if (b.position.x + reach < minX || b.position.x - reach > maxX || b.position.z + reach < minZ || b.position.z - reach > maxZ) continue;
                var c0 = Mathf.Max(0, Mathf.FloorToInt((b.position.x - reach - minX) / cellSize));
                var c1 = Mathf.Min(stride - 1, Mathf.CeilToInt((b.position.x + reach - minX) / cellSize));
                var r0 = Mathf.Max(0, Mathf.FloorToInt((b.position.z - reach - minZ) / cellSize));
                var r1 = Mathf.Min(samplesZ - 1, Mathf.CeilToInt((b.position.z + reach - minZ) / cellSize));
                for (var r = r0; r <= r1; r++)
                for (var c = c0; c <= c1; c++)
                {
                    var k = r * stride + c;
                    var level = Interiors.LevelAt(b, minX + c * cellSize, minZ + r * cellSize, heights[k]);
                    if (level.HasValue) heights[k] = level.Value;
                }
            }
        }

        /// <summary>
        /// Writes the buildings into the ground's kinds (tickets 49 and 172): an enterable building's wall band is blocked, its door gap and floor
        /// walkable and its large furniture blocked; any other building's footprint is blocked whole, as before. Returns how many cells it blocked.
        /// </summary>
        public static int BlockBuildings(GroundKind[] kinds, int columns, int rows, float minX, float minZ, float cellSize, IReadOnlyList<OverworldAsset.BuildingData> buildings,
            Dictionary<OverworldAsset.BuildingData, Interiors.Plan> plans)
        {
            var count = 0;
            var others = new List<OverworldAsset.BuildingData>();
            foreach (var b in buildings)
            {
                if (b == null || b.walkable) continue;
                if (!plans.TryGetValue(b, out var plan)) { others.Add(b); continue; }
                var reach = b.footprint.magnitude / 2f + Interiors.WallBand + 1f;
                var c0 = Mathf.Max(0, Mathf.FloorToInt((b.position.x - reach - minX) / cellSize));
                var c1 = Mathf.Min(columns - 1, Mathf.FloorToInt((b.position.x + reach - minX) / cellSize));
                var r0 = Mathf.Max(0, Mathf.FloorToInt((b.position.z - reach - minZ) / cellSize));
                var r1 = Mathf.Min(rows - 1, Mathf.FloorToInt((b.position.z + reach - minZ) / cellSize));
                for (var r = r0; r <= r1; r++)
                for (var c = c0; c <= c1; c++)
                {
                    var cell = Interiors.CellAt(b, plan, minX + (c + 0.5f) * cellSize, minZ + (r + 0.5f) * cellSize);
                    var k = r * columns + c;
                    switch (cell)
                    {
                        case Interiors.Cell.Wall:
                        case Interiors.Cell.Furniture:
                            if (kinds[k] != GroundKind.Blocked) count++;
                            kinds[k] = GroundKind.Blocked;
                            break;
                        case Interiors.Cell.Floor:
                        case Interiors.Cell.Door:
                            if (kinds[k] != GroundKind.Water) kinds[k] = GroundKind.Walkable; // a level floor, and the way in
                            break;
                    }
                }
            }
            return count + BlockFootprints(kinds, columns, rows, minX, minZ, cellSize, others);
        }

        /// <summary>Marks every cell whose middle lies under a building as blocked. Returns how many it changed.</summary>
        public static int BlockFootprints(GroundKind[] kinds, int columns, int rows, float minX, float minZ, float cellSize, IReadOnlyList<OverworldAsset.BuildingData> buildings)
        {
            var count = 0;
            foreach (var b in buildings)
            {
                if (b.walkable) continue; // stumps and cart tracks are walked over (ticket 85)
                var reach = b.footprint.magnitude / 2f;
                var c0 = Mathf.Max(0, Mathf.FloorToInt((b.position.x - reach - minX) / cellSize));
                var c1 = Mathf.Min(columns - 1, Mathf.FloorToInt((b.position.x + reach - minX) / cellSize));
                var r0 = Mathf.Max(0, Mathf.FloorToInt((b.position.z - reach - minZ) / cellSize));
                var r1 = Mathf.Min(rows - 1, Mathf.FloorToInt((b.position.z + reach - minZ) / cellSize));
                for (var r = r0; r <= r1; r++)
                for (var c = c0; c <= c1; c++)
                {
                    var x = minX + (c + 0.5f) * cellSize;
                    var z = minZ + (r + 0.5f) * cellSize;
                    if (!TownPlanner.Contains(new Vector2(b.position.x, b.position.z), b.yaw, b.footprint, x, z)) continue;
                    if (kinds[r * columns + c] != GroundKind.Blocked) count++;
                    kinds[r * columns + c] = GroundKind.Blocked;
                }
            }
            return count;
        }

        // --- Helpers ---------------------------------------------------------------------------------

        private static TerrainLayer[] TerrainLayers(string folder)
        {
            return new[]
            {
                TerrainLayer(folder, "Ground", new Color(0.45f, 0.6f, 0.32f)),
                TerrainLayer(folder, "Climbable", new Color(0.55f, 0.42f, 0.3f)),
            };
        }

        private static TerrainLayer TerrainLayer(string folder, string name, Color colour)
        {
            var path = $"{folder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer != null) return layer;
            var texturePath = $"{folder}/{name}.asset";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null)
            {
                texture = new Texture2D(4, 4);
                texture.SetPixels(Enumerable.Repeat(colour, 16).ToArray());
                texture.Apply();
                AssetDatabase.CreateAsset(texture, texturePath);
            }
            layer = new TerrainLayer { diffuseTexture = texture, tileSize = new Vector2(10f, 10f) };
            AssetDatabase.CreateAsset(layer, path);
            return layer;
        }

        private static Material TerrainMaterial(string folder)
        {
            var path = $"{folder}/TerrainEdit.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            var shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shader == null) return null;
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void EnsureFolders(string path)
        {
            var parts = path.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static float[] Flatten(float[,] grid)
        {
            var rows = grid.GetLength(0);
            var columns = grid.GetLength(1);
            var flat = new float[rows * columns];
            for (var z = 0; z < rows; z++)
            for (var x = 0; x < columns; x++)
                flat[z * columns + x] = grid[z, x];
            return flat;
        }

        private static float[,] Unflatten(float[] flat, int res)
        {
            var grid = new float[res, res];
            for (var z = 0; z < res; z++)
            for (var x = 0; x < res; x++)
                grid[z, x] = flat[z * res + x];
            return grid;
        }

        private static void WriteFloats(string path, float[] values)
        {
            using var w = new BinaryWriter(File.Create(path));
            foreach (var v in values) w.Write(v);
        }

        private static float[] ReadFloats(string path, int count)
        {
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length != count * 4) return null; // a different resolution: start over
            var values = new float[count];
            System.Buffer.BlockCopy(bytes, 0, values, 0, bytes.Length);
            return values;
        }
    }
}
