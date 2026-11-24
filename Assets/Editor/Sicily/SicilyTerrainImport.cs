using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HunterSystem.Editor
{
    /// <summary>
    /// Builds a Unity Terrain from the Sicily heightmap made by scripts/sicily_heightmap.py.
    /// Menu: Tools / Sicily / Import Heightmap as Terrain. Batch: HunterSystem.Editor.SicilyTerrainImport.Import
    /// Writes a TerrainData asset and a standalone scene; nothing existing is changed.
    /// </summary>
    public static class SicilyTerrainImport
    {
        const string RawPath = "Assets/Art/Sicily/SicilyHeightmap_AI.raw";   // 16-bit little-endian, north at the top
        const string DataPath = "Assets/Art/Sicily/SicilyTerrain_AI.asset";
        const string ScenePath = "Assets/Scenes/SicilyTerrain.unity";

        // The heightmap covers ~283 km. The game world is smaller, so the island is scaled down.
        const float TerrainWidth = 4000f;     // metres east-west and north-south (square)
        const float TerrainHeight = 600f;     // metres: what a full-white (3313 m) sample becomes

        [MenuItem("Tools/Sicily/Import Heightmap as Terrain")]
        public static void Import()
        {
            if (!File.Exists(RawPath))
            {
                Debug.LogError($"SicilyTerrainImport: missing {RawPath}. Run scripts/sicily_heightmap.py and copy sicily_heightmap.raw there.");
                return;
            }

            byte[] bytes = File.ReadAllBytes(RawPath);
            int res = Mathf.RoundToInt(Mathf.Sqrt(bytes.Length / 2f));
            if (res * res * 2 != bytes.Length)
            {
                Debug.LogError($"SicilyTerrainImport: {RawPath} is not a square 16-bit raw ({bytes.Length} bytes).");
                return;
            }

            // Raw rows run north to south; terrain rows run south (z = 0) to north.
            var heights = new float[res, res];
            for (int y = 0; y < res; y++)
            {
                int srcRow = res - 1 - y;
                for (int x = 0; x < res; x++)
                {
                    int i = (srcRow * res + x) * 2;
                    heights[y, x] = (bytes[i] | (bytes[i + 1] << 8)) / 65535f;
                }
            }

            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(DataPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, DataPath);
            }
            data.heightmapResolution = res;
            data.size = new Vector3(TerrainWidth, TerrainHeight, TerrainWidth);
            data.SetHeights(0, 0, heights);
            PaintLayers(data);
            EditorUtility.SetDirty(data);

            AssetDatabase.SetLabels(data, new[] { "AI" });
            AssetDatabase.SetLabels(AssetDatabase.LoadMainAssetAtPath(RawPath), new[] { "AI" });
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Sicily Terrain";
            go.transform.position = new Vector3(-TerrainWidth / 2f, 0f, -TerrainWidth / 2f);

            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 2600f, -2800f);
                cam.transform.rotation = Quaternion.Euler(40f, 0f, 0f);
                cam.farClipPlane = 12000f;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"SicilyTerrainImport: {res}x{res} terrain, {TerrainWidth} m wide, {TerrainHeight} m tall -> {ScenePath}");
        }

        // ---- Height and slope based texturing --------------------------------------------------------------

        const float RealMaxMetres = 3313f;   // what a full-white heightmap sample means on the real island
        const int AlphaRes = 1024;
        const float TileSize = 30f;          // metres one texture repeat covers

        // name, base colour, contrast of the speckle
        static readonly (string name, Color colour, float contrast)[] LayerDefs =
        {
            ("Sand",  new Color(0.86f, 0.79f, 0.60f), 0.10f),
            ("Grass", new Color(0.30f, 0.52f, 0.22f), 0.18f),
            ("Scrub", new Color(0.55f, 0.50f, 0.30f), 0.18f),
            ("Rock",  new Color(0.45f, 0.43f, 0.41f), 0.25f),
            ("Snow",  new Color(0.95f, 0.96f, 0.98f), 0.05f),
        };

        static void PaintLayers(TerrainData data)
        {
            var layers = new TerrainLayer[LayerDefs.Length];
            for (int i = 0; i < LayerDefs.Length; i++)
            {
                var def = LayerDefs[i];
                string texPath = $"Assets/Art/Sicily/Terrain{def.name}_AI.png";
                File.WriteAllBytes(texPath, MakeTexture(def.colour, def.contrast, 31 * (i + 1)).EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                AssetDatabase.SetLabels(tex, new[] { "AI" });

                string layerPath = $"Assets/Art/Sicily/TerrainLayer{def.name}_AI.terrainlayer";
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
                if (layer == null)
                {
                    layer = new TerrainLayer();
                    AssetDatabase.CreateAsset(layer, layerPath);
                }
                layer.diffuseTexture = tex;
                layer.tileSize = new Vector2(TileSize, TileSize);
                EditorUtility.SetDirty(layer);
                AssetDatabase.SetLabels(layer, new[] { "AI" });
                layers[i] = layer;
            }
            data.terrainLayers = layers;

            data.alphamapResolution = AlphaRes;
            var maps = new float[AlphaRes, AlphaRes, layers.Length];
            var w = new float[layers.Length];
            var coverage = new double[layers.Length];
            for (int y = 0; y < AlphaRes; y++)
            {
                float ny = y / (float)(AlphaRes - 1);
                for (int x = 0; x < AlphaRes; x++)
                {
                    float nx = x / (float)(AlphaRes - 1);
                    float metres = data.GetInterpolatedHeight(nx, ny) / TerrainHeight * RealMaxMetres;
                    float slope = data.GetSteepness(nx, ny);
                    // A little deterministic noise so the bands aren't ruler-straight contour lines.
                    metres += (Hash(x / 6, y / 6) - 0.5f) * 140f;

                    w[0] = 1f - Smooth(5f, 30f, metres);                                         // beach
                    w[1] = Smooth(5f, 40f, metres) * (1f - Smooth(350f, 700f, metres));          // lowland green
                    w[2] = Smooth(350f, 700f, metres) * (1f - Smooth(1500f, 2000f, metres));     // dry upland
                    w[3] = Smooth(1500f, 2100f, metres) * (1f - Smooth(2700f, 3000f, metres));   // high rock
                    w[4] = Smooth(2700f, 3050f, metres);                                         // snow cap

                    float steep = Smooth(32f, 46f, slope);                                       // cliffs show rock
                    for (int i = 0; i < w.Length; i++) w[i] *= 1f - steep;
                    w[3] += steep;

                    float sum = 0f;
                    for (int i = 0; i < w.Length; i++) sum += w[i];
                    for (int i = 0; i < w.Length; i++) { maps[y, x, i] = w[i] / sum; coverage[i] += w[i] / sum; }
                }
            }
            data.SetAlphamaps(0, 0, maps);
            var report = "SicilyTerrainImport: layer coverage";
            for (int i = 0; i < coverage.Length; i++) report += $" {LayerDefs[i].name} {coverage[i] / (AlphaRes * AlphaRes):P1}";
            Debug.Log(report);
        }

        static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        /// <summary>A tileable speckled placeholder texture (values wrap, so repeats don't show seams).</summary>
        static Texture2D MakeTexture(Color baseColour, float contrast, int seed)
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            {
                for (int x = 0; x < N; x++)
                {
                    float v = 0f, amp = 0.5f, norm = 0f;
                    for (int o = 0, cells = 8; o < 4; o++, cells *= 2, amp *= 0.5f)
                    {
                        float fx = x / (float)N * cells, fy = y / (float)N * cells;
                        int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
                        float tx = fx - x0, ty = fy - y0;
                        tx = tx * tx * (3f - 2f * tx); ty = ty * ty * (3f - 2f * ty);
                        float a = Hash((x0 % cells) + seed, (y0 % cells) + o);
                        float b = Hash(((x0 + 1) % cells) + seed, (y0 % cells) + o);
                        float c = Hash((x0 % cells) + seed, ((y0 + 1) % cells) + o);
                        float d = Hash(((x0 + 1) % cells) + seed, ((y0 + 1) % cells) + o);
                        v += Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty) * amp;
                        norm += amp;
                    }
                    float k = 1f + (v / norm - 0.5f) * 2f * contrast;
                    px[y * N + x] = new Color(baseColour.r * k, baseColour.g * k, baseColour.b * k, 1f);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
