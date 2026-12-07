using System;
using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace HunterSystem.Game
{
    /// <summary>
    /// The overworld's shown ground (ticket 173, ADR 0037): a smooth-shaded mesh per tile, its colour blended per vertex from
    /// grass, dirt, rock, sand, mud and road by slope, height, wetness and the region, with a little colour noise. Built from the
    /// same baked ground the simulation walks on, so the two cannot drift: its vertices sit on the ground's own samples when the
    /// cell is a whole number of the ground's cells. Rivers and lakes are a second submesh drawn with the water material. A skirt
    /// hangs down from each edge, deep enough to hide the gap to a neighbour drawn coarser, so rings of different detail meet
    /// without cracks. Pure data until <see cref="ToMesh"/>, so it is built off the main thread.
    /// </summary>
    public static class GroundMesh
    {
        public const int GroundSubmesh = 0, WaterSubmesh = 1, SubmeshCount = 2;

        /// <summary>A mesh's contents, made without Unity's mesh API.</summary>
        public sealed class MeshData
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color32> Colors = new List<Color32>();
            public readonly List<int>[] Triangles = { new List<int>(), new List<int>() };

            /// <summary>Quads along one side of the top surface (the skirt is extra).</summary>
            public int Cells;

            /// <summary>The top surface's step, in metres.</summary>
            public float Step;

            /// <summary>How many vertices the top surface has; the skirt's follow.</summary>
            public int TopVertexCount;

            /// <summary>The skirt's lowest point under each edge vertex, in order south, east, north, west (each <see cref="Cells"/> + 1 long).</summary>
            public float[][] SkirtBottoms = new float[4][];
        }

        /// <summary>The colours and rules the ground is painted by: from the environment asset (<see cref="EnvironmentAsset.GroundLook"/>), copied on the main thread.</summary>
        public sealed class Palette
        {
            public Color Grass = new Color(0.45f, 0.62f, 0.29f);
            public Color DryGrass = new Color(0.62f, 0.63f, 0.33f);
            public Color Dirt = new Color(0.47f, 0.37f, 0.25f);
            public Color Rock = new Color(0.5f, 0.48f, 0.45f);
            public Color Sand = new Color(0.86f, 0.79f, 0.58f);
            public Color Mud = new Color(0.33f, 0.27f, 0.19f);
            public Color Road = new Color(0.6f, 0.53f, 0.41f);
            public Color Plot = new Color(0.52f, 0.45f, 0.35f);
            public Color Climbable = new Color(0.55f, 0.42f, 0.3f);

            /// <summary>Slope, in degrees, where bare rock starts to show, and where it is all rock.</summary>
            public float RockFrom = 26f, RockFull = 40f;

            /// <summary>How far from a river or lake the bank is muddy, in metres.</summary>
            public float MudReach = 4f;

            /// <summary>Share of the grass turned to dry grass and dirt patches (0 to 1), and how big the patches are, in metres.</summary>
            public float DryPatches = 0.35f, PatchSize = 40f;

            /// <summary>How much each vertex's colour is lightened or darkened at random (0 to 1).</summary>
            public float ColourNoise = 0.06f;
        }

        /// <summary>What besides the tile's own ground the colours read: copied on the main thread, then safe on any.</summary>
        public sealed class Inputs
        {
            public float SeaLevel;
            public float SandAboveSea;
            public Func<float, float, float> DistanceToRoad;
            public Func<float, float, bool> UnderBuilding;

            /// <summary>The region's ground colour at (x, z), multiplied in (white for none).</summary>
            public Func<float, float, Color> RegionTint;

            public Palette Palette = new Palette();

            /// <summary>The coarsest step any neighbouring tile may be drawn at, in metres: the skirt reaches below every line such a neighbour can draw.</summary>
            public float CoarsestNeighbourStep = 16f;

            /// <summary>Extra depth under that, in metres.</summary>
            public float SkirtMargin = 0.5f;

            /// <summary>Seed for the colour noise and dry patches.</summary>
            public int Seed = 173;
        }

        /// <summary>
        /// How many quads along a side of <paramref name="size"/> metres for a wanted <paramref name="cellSize"/>: when the ground is a grid whose cells divide
        /// the side, a whole number of its cells (so every vertex is one of its samples); otherwise the nearest count.
        /// </summary>
        public static int CellsFor(IGround ground, float size, float cellSize)
        {
            var wanted = Math.Max(1, (int)Math.Round(size / cellSize));
            if (ground is HeightmapGround grid && grid.CellSize > 0f)
            {
                var gridCells = size / grid.CellSize;
                var whole = (int)Math.Round(gridCells);
                if (whole >= 1 && Math.Abs(gridCells - whole) < 1e-3f)
                {
                    var per = Math.Max(1, (int)Math.Round(cellSize / grid.CellSize));
                    while (per > 1 && whole % per != 0) per--;
                    return whole / per;
                }
            }
            return wanted;
        }

        /// <summary>The mesh for the square from (<paramref name="minX"/>, <paramref name="minZ"/>), <paramref name="size"/> across, in local coordinates from that corner.</summary>
        public static MeshData BuildData(IGround ground, float minX, float minZ, float size, float cellSize, Inputs inputs)
        {
            if (ground == null) throw new ArgumentNullException(nameof(ground));
            if (cellSize <= 0f || size <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize));
            inputs ??= new Inputs();
            var palette = inputs.Palette ?? new Palette();
            var cells = CellsFor(ground, size, cellSize);
            var step = size / cells;
            var n = cells + 1;
            var data = new MeshData { Cells = cells, Step = step };

            // Heights on the grid, and which cells are rivers and lakes.
            var heights = new float[n * n];
            for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
                heights[j * n + i] = ground.HeightAt(new Vec3(minX + i * step, 0f, minZ + j * step));
            var wetCell = new bool[cells * cells];
            var kinds = new GroundKind[cells * cells];
            for (var j = 0; j < cells; j++)
            for (var i = 0; i < cells; i++)
            {
                var cx = minX + (i + 0.5f) * step;
                var cz = minZ + (j + 0.5f) * step;
                var kind = ground.KindAt(new Vec3(cx, 0f, cz));
                kinds[j * cells + i] = kind;
                var middle = (heights[j * n + i] + heights[j * n + i + 1] + heights[(j + 1) * n + i] + heights[(j + 1) * n + i + 1]) / 4f;
                wetCell[j * cells + i] = kind == GroundKind.Water && middle >= inputs.SeaLevel;
            }

            // How far each vertex is from a river or lake, in metres (a two-pass chamfer over the grid, capped at the mud's reach).
            var wet = new float[n * n];
            var far = palette.MudReach + step;
            for (var k = 0; k < wet.Length; k++) wet[k] = far;
            for (var j = 0; j < cells; j++)
            for (var i = 0; i < cells; i++)
                if (wetCell[j * cells + i])
                {
                    wet[j * n + i] = 0f; wet[j * n + i + 1] = 0f; wet[(j + 1) * n + i] = 0f; wet[(j + 1) * n + i + 1] = 0f;
                }
            var diagonal = step * 1.41421356f;
            for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
            {
                var d = wet[j * n + i];
                if (i > 0) d = Math.Min(d, wet[j * n + i - 1] + step);
                if (j > 0) d = Math.Min(d, wet[(j - 1) * n + i] + step);
                if (i > 0 && j > 0) d = Math.Min(d, wet[(j - 1) * n + i - 1] + diagonal);
                if (i < n - 1 && j > 0) d = Math.Min(d, wet[(j - 1) * n + i + 1] + diagonal);
                wet[j * n + i] = d;
            }
            for (var j = n - 1; j >= 0; j--)
            for (var i = n - 1; i >= 0; i--)
            {
                var d = wet[j * n + i];
                if (i < n - 1) d = Math.Min(d, wet[j * n + i + 1] + step);
                if (j < n - 1) d = Math.Min(d, wet[(j + 1) * n + i] + step);
                if (i < n - 1 && j < n - 1) d = Math.Min(d, wet[(j + 1) * n + i + 1] + diagonal);
                if (i > 0 && j < n - 1) d = Math.Min(d, wet[(j + 1) * n + i - 1] + diagonal);
                wet[j * n + i] = d;
            }

            // The top surface: one vertex per sample, smooth normals from the heights round it.
            for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
            {
                var h = heights[j * n + i];
                var hl = i > 0 ? heights[j * n + i - 1] : ground.HeightAt(new Vec3(minX + (i - 1) * step, 0f, minZ + j * step));
                var hr = i < n - 1 ? heights[j * n + i + 1] : ground.HeightAt(new Vec3(minX + (i + 1) * step, 0f, minZ + j * step));
                var hd = j > 0 ? heights[(j - 1) * n + i] : ground.HeightAt(new Vec3(minX + i * step, 0f, minZ + (j - 1) * step));
                var hu = j < n - 1 ? heights[(j + 1) * n + i] : ground.HeightAt(new Vec3(minX + i * step, 0f, minZ + (j + 1) * step));
                var normal = new Vector3(hl - hr, 2f * step, hd - hu).normalized;
                data.Vertices.Add(new Vector3(i * step, h, j * step));
                data.Normals.Add(normal);
                var kind = CornerKind(kinds, cells, i, j);
                data.Colors.Add(ColourAt(minX + i * step, minZ + j * step, h, normal, kind, wet[j * n + i], inputs, palette));
            }
            data.TopVertexCount = data.Vertices.Count;

            for (var j = 0; j < cells; j++)
            for (var i = 0; i < cells; i++)
            {
                var a = j * n + i;
                var b = a + 1;
                var c = a + n;
                var d = c + 1;
                var list = data.Triangles[wetCell[j * cells + i] ? WaterSubmesh : GroundSubmesh];
                // Clockwise seen from above, so the faces point up in Unity; the diagonal as the flat-shaded ground had it.
                list.Add(a); list.Add(c); list.Add(b);
                list.Add(b); list.Add(c); list.Add(d);
            }

            AddSkirts(data, heights, n, step, inputs);
            return data;
        }

        /// <summary>The kind most telling at a vertex: of the (up to) four cells round it, blocked or climbable over walkable.</summary>
        private static GroundKind CornerKind(GroundKind[] kinds, int cells, int i, int j)
        {
            var result = GroundKind.Walkable;
            var blocked = 0;
            for (var dj = -1; dj <= 0; dj++)
            for (var di = -1; di <= 0; di++)
            {
                var ci = i + di;
                var cj = j + dj;
                if (ci < 0 || cj < 0 || ci >= cells || cj >= cells) continue;
                var k = kinds[cj * cells + ci];
                if (k == GroundKind.Blocked) blocked++;
                else if (k == GroundKind.Climbable) result = GroundKind.Climbable;
            }
            return blocked >= 2 ? GroundKind.Blocked : result;
        }

        /// <summary>A vertex's colour: the region's grass, dried in patches, muddied by water, sanded by the sea, bared to rock when steep, and a road where one runs.</summary>
        public static Color32 ColourAt(float x, float z, float height, Vector3 normal, GroundKind kind, float distanceToWater, Inputs inputs, Palette palette)
        {
            var slope = Mathf.Acos(Mathf.Clamp(normal.y, -1f, 1f)) * Mathf.Rad2Deg;
            var tint = inputs.RegionTint != null ? inputs.RegionTint(x, z) : Color.white;
            var grass = palette.Grass * tint;
            var dry = palette.DryGrass * tint;
            var patch = EnvironmentScatter.Patch(inputs.Seed, 17, x / Mathf.Max(1f, palette.PatchSize), z / Mathf.Max(1f, palette.PatchSize));
            var fine = EnvironmentScatter.Patch(inputs.Seed, 29, x / 6f, z / 6f);
            var dryShare = Mathf.Clamp01((patch - (1f - palette.DryPatches)) / Mathf.Max(0.05f, palette.DryPatches)) * 0.8f + (fine - 0.5f) * 0.25f;
            var colour = Color.Lerp(grass, dry, Mathf.Clamp01(dryShare));
            var dirt = Mathf.Clamp01((slope - palette.RockFrom * 0.55f) / Mathf.Max(1f, palette.RockFrom * 0.45f)) * 0.6f;
            colour = Color.Lerp(colour, palette.Dirt * Color.Lerp(Color.white, tint, 0.5f), dirt);
            var mud = palette.MudReach > 0f ? 1f - Mathf.Clamp01(distanceToWater / palette.MudReach) : 0f;
            colour = Color.Lerp(colour, palette.Mud, mud * 0.85f);
            var sand = 1f - Mathf.Clamp01((height - (inputs.SeaLevel + inputs.SandAboveSea * 0.5f)) / Mathf.Max(0.1f, inputs.SandAboveSea));
            colour = Color.Lerp(colour, palette.Sand, sand);
            var rock = Mathf.Clamp01((slope - palette.RockFrom) / Mathf.Max(1f, palette.RockFull - palette.RockFrom));
            var underBuilding = inputs.UnderBuilding != null && inputs.UnderBuilding(x, z);
            if (kind == GroundKind.Blocked && !underBuilding) rock = Mathf.Max(rock, 0.85f);
            colour = Color.Lerp(colour, palette.Rock, rock);
            if (kind == GroundKind.Climbable) colour = Color.Lerp(colour, palette.Climbable, 0.75f);
            var road = inputs.DistanceToRoad != null ? 1f - Mathf.Clamp01((inputs.DistanceToRoad(x, z) + 0.4f) / 1.2f) : 0f;
            if (underBuilding) road = Mathf.Max(road, 0.9f);
            colour = Color.Lerp(colour, underBuilding ? palette.Plot : palette.Road, road);
            var noise = (EnvironmentScatter.Unit(EnvironmentScatter.Hash(inputs.Seed, 91, Mathf.FloorToInt(x * 1.7f), Mathf.FloorToInt(z * 1.7f))) - 0.5f) * 2f * palette.ColourNoise;
            colour *= 1f + noise;
            colour.a = 1f;
            return (Color32)colour;
        }

        /// <summary>
        /// A skirt under each edge: a strip of triangles from the edge straight down to below the lowest the ground comes within
        /// <see cref="Inputs.CoarsestNeighbourStep"/> along that edge, so whatever line a coarser neighbour draws there is above its bottom.
        /// </summary>
        private static void AddSkirts(MeshData data, float[] heights, int n, float step, Inputs inputs)
        {
            var reach = Math.Max(1, (int)Math.Ceiling(inputs.CoarsestNeighbourStep / step));
            // South (j = 0, i up), east (i = n-1, j up), north (j = n-1, i up), west (i = 0, j up).
            for (var side = 0; side < 4; side++)
            {
                int Index(int t) => side switch
                {
                    0 => t,
                    1 => t * n + (n - 1),
                    2 => (n - 1) * n + t,
                    _ => t * n,
                };
                var bottoms = new float[n];
                for (var t = 0; t < n; t++)
                {
                    var low = heights[Index(t)];
                    for (var s = Math.Max(0, t - reach); s <= Math.Min(n - 1, t + reach); s++) low = Math.Min(low, heights[Index(s)]);
                    bottoms[t] = low - inputs.SkirtMargin;
                }
                data.SkirtBottoms[side] = bottoms;
                var first = data.Vertices.Count;
                for (var t = 0; t < n; t++)
                {
                    var top = data.Vertices[Index(t)];
                    data.Vertices.Add(new Vector3(top.x, bottoms[t], top.z));
                    data.Normals.Add(data.Normals[Index(t)]);
                    data.Colors.Add(data.Colors[Index(t)]);
                }
                var list = data.Triangles[GroundSubmesh];
                for (var t = 0; t < n - 1; t++)
                {
                    var a = Index(t);
                    var b = Index(t + 1);
                    var la = first + t;
                    var lb = first + t + 1;
                    // Facing out of the tile: south and east faces wind one way, north and west the other.
                    if (side == 0 || side == 3) { list.Add(a); list.Add(b); list.Add(la); list.Add(b); list.Add(lb); list.Add(la); }
                    else { list.Add(a); list.Add(la); list.Add(b); list.Add(b); list.Add(la); list.Add(lb); }
                }
            }
        }

        /// <summary>The height a built mesh draws at local (<paramref name="x"/>, <paramref name="z"/>) on its top surface, the way its triangles cut each quad.</summary>
        public static float DrawnHeight(MeshData data, float x, float z)
        {
            var n = data.Cells + 1;
            var gx = Mathf.Clamp(x / data.Step, 0f, data.Cells);
            var gz = Mathf.Clamp(z / data.Step, 0f, data.Cells);
            var i = Math.Min((int)gx, data.Cells - 1);
            var j = Math.Min((int)gz, data.Cells - 1);
            var fx = gx - i;
            var fz = gz - j;
            var a = data.Vertices[j * n + i].y;
            var b = data.Vertices[j * n + i + 1].y;
            var c = data.Vertices[(j + 1) * n + i].y;
            var d = data.Vertices[(j + 1) * n + i + 1].y;
            // Triangles (a, c, b) and (b, c, d): the diagonal runs from b to c.
            return fx + fz <= 1f ? a + (b - a) * fx + (c - a) * fz : d + (c - d) * (1f - fx) + (b - d) * (1f - fz);
        }

        /// <summary>Turns built contents into a Mesh. Main thread only.</summary>
        public static Mesh ToMesh(MeshData data)
        {
            var mesh = new Mesh { name = "Ground", indexFormat = data.Vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(data.Vertices);
            mesh.SetNormals(data.Normals);
            mesh.SetColors(data.Colors);
            mesh.subMeshCount = SubmeshCount;
            for (var s = 0; s < SubmeshCount; s++) mesh.SetTriangles(data.Triangles[s], s, false);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
