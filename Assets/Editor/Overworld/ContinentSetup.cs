using System.Collections.Generic;
using System.IO;
using System.Linq;
using HunterSystem.Game;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// The whole continent's terrain recipe (tickets 39, 45 and 122), from the elevation and water maps in
    /// docs/maps (made from Sicily's real data by scripts/make-sicily-maps.py). Copies the maps into the project with the
    /// import settings the pipeline needs (readable, linear, uncompressed, 16-bit heights), labels them
    /// "AI" (placeholders to replace), and makes or refreshes Assets/Data/Overworld/ContinentSource.asset.
    /// Generating and baking the full map is ticket 45.
    /// </summary>
    public static class ContinentSetup
    {
        public const string MapsFolder = "Assets/Art/Maps";
        public const string HeightsPath = MapsFolder + "/overworld-heights-ai.png";
        public const string WaterPath = MapsFolder + "/overworld-water-ai.png";
        public const string SourcePath = "Assets/Data/Overworld/ContinentSource.asset";
        public const string AiLabel = "AI";

        /// <summary>
        /// Metres for the heights map's white (scripts/make-sicily-maps.py HEIGHT_SCALE). Real heights are scaled 1:15 and
        /// stretched by <see cref="HeightStretch"/>, so Etna's 3,357 m is about 895 m.
        /// </summary>
        public const float HeightScale = 900f;

        /// <summary>How much the 1:15 heights are stretched (ADR 0028, ticket 122); the script's HEIGHT_STRETCH.</summary>
        public const float HeightStretch = 4f;

        /// <summary>The map's size (ticket 122): Sicily with the Egadi and Aeolian islands at 1:15, 21 km east to west and 16 km north to south.</summary>
        public const float TileSize = 250f;
        public const int TilesX = 84;   // 21 km
        public const int TilesZ = 64;   // 16 km

        /// <summary>Where the map's centre (the world's origin) is on Earth, and the scale (scripts/make-sicily-maps.py).</summary>
        public const double CentreLon = 13.95, CentreLat = 37.75, RealMetresPerGameMetre = 15.0;
        private const double MetresPerDegreeLat = 111100.0, MetresPerDegreeLonAtEquator = 111320.0;

        /// <summary>The world position (x east, z north, metres from the origin) of a place on Earth. The same formula as the maps script.</summary>
        public static Vector2 GeoToWorld(double latitude, double longitude)
        {
            var y = (latitude - CentreLat) * MetresPerDegreeLat;
            var x = (longitude - CentreLon) * MetresPerDegreeLonAtEquator * System.Math.Cos(latitude * System.Math.PI / 180.0);
            return new Vector2((float)(x / RealMetresPerGameMetre), (float)(y / RealMetresPerGameMetre));
        }

        [MenuItem("Hunter System/Overworld/Set Up Continent Recipe")]
        public static void SetUpFromMenu()
        {
            var source = SetUp();
            Selection.activeObject = source;
            Debug.Log($"Continent recipe ready: {SourcePath} ({TilesX} × {TilesZ} tiles of {TileSize} m), heights and water from {MapsFolder} (labelled {AiLabel}).");
        }

        /// <summary>For batch mode: Unity -batchmode -executeMethod HunterSystem.Editor.ContinentSetup.SetUpBatch -quit.</summary>
        public static void SetUpBatch() => SetUp();

        public static OverworldSourceAsset SetUp()
        {
            Directory.CreateDirectory(MapsFolder);
            var docs = Path.Combine(Application.dataPath, "..", "docs", "maps");
            ImportMap(Path.Combine(docs, "overworld-heights-ai.png"), HeightsPath, sixteenBit: true);
            ImportMap(Path.Combine(docs, "overworld-water-ai.png"), WaterPath, sixteenBit: false);

            var source = AssetDatabase.LoadAssetAtPath<OverworldSourceAsset>(SourcePath);
            var created = source == null;
            if (created) source = ScriptableObject.CreateInstance<OverworldSourceAsset>();

            source.outputName = "Continent";
            source.tileSize = TileSize;
            source.tilesX = TilesX;
            source.tilesZ = TilesZ;
            source.origin = new Vector2(-TilesX * TileSize / 2f, -TilesZ * TileSize / 2f); // the map's centre at the origin (ADR 0015)
            source.heightmapResolution = 257;
            source.maxHeight = HeightScale + 20f;
            source.heights.baseHeight = 0f;
            source.heights.noiseAmplitude = 0.3f; // Sicily's real heights have all the hills; a touch of texture only, small enough not to push a road over the walkable slope (ticket 124)
            source.heights.noiseScale = 40f;
            source.heights.paintedHeights = AssetDatabase.LoadAssetAtPath<Texture2D>(HeightsPath);
            source.heights.paintedHeightScale = HeightScale;
            source.heights.paintedWater = AssetDatabase.LoadAssetAtPath<Texture2D>(WaterPath);
            source.rules.seaLevel = 4f;
            source.deepSeaBelow = 1.6f; // the open sea floor is 0, and the recipe's noise adds up to 1 m (ticket 126)
            source.rules.maxWalkableSlopeDegrees = 40f;
            source.bakeFromRecipe = true; // 1,302 tiles: no Unity Terrain for all of them (ticket 45)
            source.heights.stamps = Stamps(source);
            source.heights.Refresh();

            if (created) AssetDatabase.CreateAsset(source, SourcePath);
            else EditorUtility.SetDirty(source);
            AssetDatabase.SaveAssets();
            return source;
        }

        /// <summary>
        /// The continent's stamps from <see cref="ContinentLayout"/>: a level square at each town and castle, each
        /// road levelled across its width, and a bridge wherever a road crosses the sea, a river or a lake.
        /// </summary>
        public static List<HeightStamp> Stamps(OverworldSourceAsset source)
        {
            var min = source.origin;
            var size = source.AreaSize;

            var stamps = new List<HeightStamp>
            {
                Stamp("Square: " + ContinentLayout.GuildTown.Name, HeightStampKind.Flatten, 72f, 0f, 50f, ContinentLayout.GuildTown.Position),
            };
            stamps.AddRange(ContinentLayout.Settlements.Select(p => Stamp("Square: " + p.Name, HeightStampKind.Flatten, p.Castle ? 45f : 35f, 0f, 40f, p.Position) /* bigger places, ticket 84 */));
            source.heights.stamps = stamps;
            source.heights.Refresh();

            // Bridges: where a road, before it is laid, would be under the sea or in a river or lake. Only real water:
            // low dry land just above the sea is walked over (a bridge there would have no water to flow under it).
            var bridges = new List<HeightStamp>();
            foreach (var road in ContinentLayout.Roads)
            {
                var line = road.Points.ToList();
                var steps = Walk(line, 4f);
                int? wetFrom = null;
                var lastWet = -1;
                for (var i = 0; i <= steps.Count; i++)
                {
                    var wet = i < steps.Count && (source.heights.Sample(steps[i].x, steps[i].y, min, size) < source.rules.seaLevel ||
                                                  source.heights.IsPaintedWater(steps[i].x, steps[i].y, min, size));
                    if (wet)
                    {
                        wetFrom ??= i;
                        lastWet = i;
                        continue;
                    }
                    if (wetFrom == null) continue;
                    // A dry gap shorter than the ramps (a river's two arms, a sandbar) stays under one bridge, so each end has its full
                    // 16 m of dry land to ramp down on after the last of the water (ticket 124).
                    if (i < steps.Count && i - lastWet <= 4) continue;
                    var from = Mathf.Max(0, wetFrom.Value - 4);   // 16 m of ramp onto dry land each side
                    var to = Mathf.Min(steps.Count - 1, lastWet + 4);
                    bridges.Add(Stamp($"Bridge: {road.Name} {bridges.Count + 1}", HeightStampKind.Bridge, 5f, source.rules.seaLevel + 3f, 10f,
                        steps.GetRange(from, to - from + 1).ToArray()));
                    wetFrom = null;
                }
            }
            // The order matters (ticket 124): bridges, then the town squares, then the roads. Each road is graded (below), and its grading holds
            // it at the level of any square it passes through, so it meets the square without a step. Laid last, the road keeps its grade through
            // the ring where a square's levelling fades into the hillside; laid before the squares, that ring tilted it past what walkers climb
            // (Erice, Caltanissetta and Agrigento, on their hills).
            var squares = stamps.ToList();
            stamps.Clear();
            stamps.AddRange(bridges);
            stamps.AddRange(squares);
            // Each road is graded: a hillside steeper than walkers climb is cut away (a dip filled) in steps up the slope (ticket 124).
            stamps.AddRange(ContinentLayout.Roads.Select(r =>
            {
                var road = Stamp("Road: " + r.Name, HeightStampKind.Flatten, 4f, 0f, 12f, r.Points);
                road.maxGrade = RoadGrade;
                return road;
            }));
            return stamps;
        }

        /// <summary>
        /// The steepest a road climbs along its line: 0.35 is 19 degrees. The roads are found winding round hills and zig-zagging up them
        /// (scripts/make-sicily-roads.py), so most never need it; where one had to climb harder, the grading cuts it down to this (the
        /// developer, 2026-11-26: "make those roads bend around so its not so steep").
        /// </summary>
        public const float RoadGrade = 0.35f;

        /// <summary>Points every <paramref name="step"/> metres along a polyline.</summary>
        public static List<Vector2> Walk(IReadOnlyList<Vector2> line, float step)
        {
            var points = new List<Vector2> { line[0] };
            for (var i = 1; i < line.Count; i++)
            {
                var a = line[i - 1];
                var b = line[i];
                var count = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / step));
                for (var k = 1; k <= count; k++) points.Add(Vector2.Lerp(a, b, k / (float)count));
            }
            return points;
        }

        private static HeightStamp Stamp(string label, HeightStampKind kind, float radius, float height, float blend, params Vector2[] points) =>
            new HeightStamp { label = label, kind = kind, radius = radius, height = height, blend = blend, points = new List<Vector2>(points) };

        private static void ImportMap(string from, string to, bool sixteenBit)
        {
            if (!File.Exists(from)) throw new FileNotFoundException($"Run scripts/make-sicily-maps.py first: {from} is missing.", from);
            File.Copy(from, to, overwrite: true);
            AssetDatabase.ImportAsset(to, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(to);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false;           // heights are numbers, not colours
            importer.isReadable = true;             // the pipeline reads pixels
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            var settings = importer.GetDefaultPlatformTextureSettings();
            settings.format = sixteenBit ? TextureImporterFormat.R16 : TextureImporterFormat.R8;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
            AssetDatabase.SetLabels(AssetDatabase.LoadMainAssetAtPath(to), new[] { AiLabel }); // a placeholder to replace
        }
    }
}
