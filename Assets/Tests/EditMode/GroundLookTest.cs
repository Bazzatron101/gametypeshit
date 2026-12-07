using System;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Finer ground and a more natural look (ticket 173): the ground's mesh at 1 m and 4 m, rings that meet without cracks, drawn heights
    /// that match the ground the simulation walks on, smooth normals and blended colours, ground cover kept off streets, buildings,
    /// fields and water, and nature that varies but is the same every time.
    /// </summary>
    public class GroundLookTest
    {
        private const float TileSize = 250f;
        private const int GroundCells = 256; // the baked tiles' grid: about 0.98 m

        /// <summary>Rolling hills with a steep bank and small bumps, as the bake makes them, on one 250 m tile from (x0, z0).</summary>
        private static HeightmapGround Hills(float x0 = 0f, float z0 = 0f, Func<int, int, GroundKind> kind = null)
        {
            var cell = TileSize / GroundCells;
            var heights = new float[(GroundCells + 1) * (GroundCells + 1)];
            for (var j = 0; j <= GroundCells; j++)
            for (var i = 0; i <= GroundCells; i++)
            {
                var x = x0 + i * cell;
                var z = z0 + j * cell;
                heights[j * (GroundCells + 1) + i] = 20f + 12f * Mathf.Sin(x / 37f) * Mathf.Cos(z / 51f) + 8f * Mathf.Clamp01((x - 150f) / 25f)
                                                     + GroundBake.DetailNoise(x, z, 7f, 173) * 0.2f;
            }
            var kinds = new GroundKind[GroundCells * GroundCells];
            if (kind != null)
                for (var j = 0; j < GroundCells; j++)
                for (var i = 0; i < GroundCells; i++) kinds[j * GroundCells + i] = kind(i, j);
            return new HeightmapGround(x0, z0, cell, GroundCells, GroundCells, heights, kinds);
        }

        private static GroundMesh.Inputs Inputs() => new GroundMesh.Inputs { SeaLevel = 4f, SandAboveSea = 1.2f, CoarsestNeighbourStep = 16f };

        [Test]
        public void CloseUpIsAboutOneMetreAndFarIsFourOnTheGroundsOwnSamples()
        {
            var ground = Hills();
            var near = GroundMesh.BuildData(ground, 0f, 0f, TileSize, 1f, Inputs());
            var far = GroundMesh.BuildData(ground, 0f, 0f, TileSize, 4f, Inputs());
            Assert.That(near.Cells, Is.EqualTo(256), "one cell per ground cell: every vertex on a sample");
            Assert.That(near.Step, Is.EqualTo(TileSize / 256f).Within(1e-4f));
            Assert.That(far.Cells, Is.EqualTo(64), "four ground cells a cell");
            Assert.That(far.Step, Is.EqualTo(TileSize / 64f).Within(1e-4f));
            Assert.That(near.TopVertexCount, Is.EqualTo(257 * 257), "smooth: one vertex per sample, shared by its triangles");
            Assert.That(near.Triangles.Sum(t => t.Count) / 3, Is.EqualTo(256 * 256 * 2 + 4 * 256 * 2), "two triangles a cell, and the skirt");
            var mesh = GroundMesh.ToMesh(near);
            try
            {
                Assert.That(mesh.subMeshCount, Is.EqualTo(GroundMesh.SubmeshCount));
                Assert.That(mesh.colors32.Length, Is.EqualTo(mesh.vertexCount), "every vertex has its blended colour");
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void TheCellChosenFollowsTheRingsAndLowMayKeepACoarserOne()
        {
            var asset = ScriptableObject.CreateInstance<OverworldAsset>();
            try
            {
                asset.SetGroundDetail(1f, 2f, 4f, 16f, 150f, 350f);
                Assert.That(asset.CellForDistance(0f, 2), Is.EqualTo(1f), "inside the tile, on High");
                Assert.That(asset.CellForDistance(149f, 1), Is.EqualTo(1f), "close up on Medium");
                Assert.That(asset.CellForDistance(200f, 2), Is.EqualTo(2f), "the middle ring");
                Assert.That(asset.CellForDistance(500f, 2), Is.EqualTo(4f), "far");
                Assert.That(asset.CellForDistance(0f, 0), Is.EqualTo(2f), "Low keeps a coarser close-up cell");
            }
            finally { UnityEngine.Object.DestroyImmediate(asset); }
        }

        [Test]
        public void DrawnHeightMatchesTheGroundTheSimulationWalksOn()
        {
            var ground = Hills();
            var data = GroundMesh.BuildData(ground, 0f, 0f, TileSize, 1f, Inputs());
            var worst = 0f;
            for (var k = 0; k < 4000; k++)
            {
                var x = EnvironmentScatter.Unit(EnvironmentScatter.Hash(1, 2, k, 0)) * TileSize;
                var z = EnvironmentScatter.Unit(EnvironmentScatter.Hash(1, 3, k, 0)) * TileSize;
                worst = Mathf.Max(worst, Mathf.Abs(GroundMesh.DrawnHeight(data, x, z) - ground.HeightAt(new Vec3(x, 0f, z))));
            }
            Assert.That(worst, Is.LessThan(0.05f), "within a few centimetres everywhere");
        }

        [Test]
        public void RingsOfDifferentDetailMeetWithoutCracks()
        {
            // Two tiles side by side: the west one close up (1 m), the east one far (4 m). Along their shared edge each one's skirt reaches
            // below the line the other draws, so no gap shows from either side.
            var west = Hills();
            var east = Hills(TileSize, 0f);
            var fine = GroundMesh.BuildData(west, 0f, 0f, TileSize, 1f, Inputs());
            var coarse = GroundMesh.BuildData(east, TileSize, 0f, TileSize, 4f, Inputs());
            var fineEast = fine.SkirtBottoms[1];   // the fine tile's east edge
            var coarseWest = coarse.SkirtBottoms[3]; // the coarse tile's west edge
            for (var t = 0; t <= 1000; t++)
            {
                var z = t * TileSize / 1000f;
                var fineTop = EdgeHeight(fine, fine.Cells, z, east: true);
                var coarseTop = EdgeHeight(coarse, coarse.Cells, z, east: false);
                Assert.That(Interpolate(fineEast, fine.Step, z), Is.LessThan(coarseTop), $"the fine skirt is below the coarse edge at z = {z}");
                Assert.That(Interpolate(coarseWest, coarse.Step, z), Is.LessThan(fineTop), $"the coarse skirt is below the fine edge at z = {z}");
            }
        }

        private static float EdgeHeight(GroundMesh.MeshData data, int cells, float z, bool east)
        {
            var n = cells + 1;
            var g = Mathf.Clamp(z / data.Step, 0f, cells);
            var j = Mathf.Min((int)g, cells - 1);
            var f = g - j;
            var i = east ? cells : 0;
            return Mathf.Lerp(data.Vertices[j * n + i].y, data.Vertices[(j + 1) * n + i].y, f);
        }

        private static float Interpolate(float[] values, float step, float at)
        {
            var g = Mathf.Clamp(at / step, 0f, values.Length - 1);
            var j = Mathf.Min((int)g, values.Length - 2);
            return Mathf.Lerp(values[j], values[j + 1], g - j);
        }

        /// <summary>
        /// Ticket 173's measure of a tile: how long its mesh takes to build (off the main thread) and how much memory it holds, at 1, 2 and 4 m,
        /// against the flat-shaded 4 m mesh it replaces. Written to the test's output for the ticket.
        /// </summary>
        [Test]
        public void ATilesMeshIsQuickToBuildAndSmallEnough()
        {
            var ground = Hills();
            var inputs = Inputs();
            GroundMesh.BuildData(ground, 0f, 0f, TileSize, 4f, inputs); // warmed up
            (double ms, int vertices, int triangles) Measure(System.Func<(int, int)> build)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                (int, int) size = default;
                for (var i = 0; i < 3; i++) size = build();
                return (watch.Elapsed.TotalMilliseconds / 3, size.Item1, size.Item2);
            }
            (int, int) Smooth(float cell)
            {
                var d = GroundMesh.BuildData(ground, 0f, 0f, TileSize, cell, inputs);
                return (d.Vertices.Count, d.Triangles.Sum(t => t.Count) / 3);
            }
            var near = Measure(() => Smooth(1f));
            var mid = Measure(() => Smooth(2f));
            var far = Measure(() => Smooth(4f));
            var old = Measure(() =>
            {
                var d = FlatTerrainMesh.BuildData(ground, 0f, 0f, TileSize, 4f, _ => TerrainSurface.Grass);
                return (d.Vertices.Count, d.Triangles.Sum(t => t.Count) / 3);
            });
            // Position, normal and colour per vertex (12 + 12 + 4 bytes), 16-bit indices under 65,536 vertices.
            long Bytes((double, int vertices, int triangles) m) => m.vertices * 28L + m.triangles * 3L * (m.vertices > 65535 ? 4 : 2);
            TestContext.WriteLine($"tile mesh build (one 250 m tile, off the main thread): 1 m {near.ms:0.0} ms, {near.vertices} vertices, {near.triangles} triangles, {Bytes(near) / 1024} KB; " +
                                  $"2 m {mid.ms:0.0} ms, {mid.vertices} v, {Bytes(mid) / 1024} KB; 4 m {far.ms:0.0} ms, {far.vertices} v, {Bytes(far) / 1024} KB; " +
                                  $"before (flat-shaded, 4 m) {old.ms:0.0} ms, {old.vertices} vertices, {old.triangles} triangles, {(old.vertices * 24L + old.triangles * 6L) / 1024} KB");
            var mesh = GroundMesh.ToMesh(GroundMesh.BuildData(ground, 0f, 0f, TileSize, 1f, inputs));
            try { Assert.That(mesh.indexFormat, Is.EqualTo(near.vertices > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16), "32-bit indices once a tile needs them"); }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
            Assert.That(near.vertices, Is.LessThan(258 * 258 + 4 * 258), "smooth shading shares its vertices: one a sample, and the skirt's");
            Assert.That(near.ms, Is.LessThan(1000), "built in well under a second, off the main thread");
        }

        [Test]
        public void TheGroundIsSmoothShadedAndBlendsItsColours()
        {
            var ground = Hills(kind: (i, j) => i > 200 && j > 200 ? GroundKind.Water : GroundKind.Walkable);
            var inputs = Inputs();
            var data = GroundMesh.BuildData(ground, 0f, 0f, TileSize, 1f, inputs);
            var n = data.Cells + 1;
            // Neighbouring normals differ only a little on the hills: no facets.
            var turn = Vector3.Angle(data.Normals[100 * n + 100], data.Normals[100 * n + 101]);
            Assert.That(turn, Is.LessThan(10f));
            // Steep ground is rock-coloured, gentle ground grass-coloured, a river's bank muddy.
            var palette = inputs.Palette;
            var steep = GroundMesh.ColourAt(10f, 10f, 30f, new Vector3(0.8f, 0.3f, 0f).normalized, GroundKind.Walkable, 99f, inputs, palette);
            var gentle = GroundMesh.ColourAt(10f, 10f, 30f, Vector3.up, GroundKind.Walkable, 99f, inputs, palette);
            var bank = GroundMesh.ColourAt(10f, 10f, 30f, Vector3.up, GroundKind.Walkable, 0f, inputs, palette);
            var beach = GroundMesh.ColourAt(10f, 10f, 4.2f, Vector3.up, GroundKind.Walkable, 99f, inputs, palette);
            Assert.That(Distance(steep, palette.Rock), Is.LessThan(Distance(steep, palette.Grass)), "bare rock on a cliff");
            Assert.That(Distance(gentle, palette.Rock), Is.GreaterThan(Distance(gentle, palette.Grass) * 0.5f), "grass on the gentle ground");
            Assert.That(Distance(bank, palette.Mud), Is.LessThan(Distance(gentle, palette.Mud)), "mud by the river");
            Assert.That(Distance(beach, palette.Sand), Is.LessThan(0.2f), "sand at the shore");
            Assert.That(data.Triangles[GroundMesh.WaterSubmesh], Is.Not.Empty, "the river is its own submesh, in the water material");
        }

        private static float Distance(Color32 a, Color b) => Mathf.Abs(a.r / 255f - b.r) + Mathf.Abs(a.g / 255f - b.g) + Mathf.Abs(a.b / 255f - b.b);

        [Test]
        public void TheSameTileIsBuiltTheSameEveryTime()
        {
            var a = GroundMesh.BuildData(Hills(), 0f, 0f, TileSize, 2f, Inputs());
            var b = GroundMesh.BuildData(Hills(), 0f, 0f, TileSize, 2f, Inputs());
            Assert.That(b.Vertices, Is.EqualTo(a.Vertices));
            Assert.That(b.Colors, Is.EqualTo(a.Colors));
        }

        [Test]
        public void TheBakesDetailMatchesAcrossATilesEdge()
        {
            // Two tiles baked apart from the same recipe give the same heights on the edge they share.
            const int stride = 9;
            const float cell = 1f;
            float Recipe(float x, float z) => 10f + x * 0.3f + Mathf.Sin(z / 3f) * 2f;
            float[] Bake(float minX)
            {
                var wide = stride + 2;
                var extended = new float[wide * wide];
                for (var z = 0; z < wide; z++)
                for (var x = 0; x < wide; x++) extended[z * wide + x] = Recipe(minX + (x - 1) * cell, (z - 1) * cell);
                var result = new float[stride * stride];
                GroundBake.AddDetail(extended, stride, minX, 0f, cell, 0.3f, 5f, 1.5f, 0.6f, (x, z) => x > 12f, result);
                return result;
            }
            var west = Bake(0f);
            var east = Bake((stride - 1) * cell);
            for (var z = 0; z < stride; z++)
                Assert.That(east[z * stride], Is.EqualTo(west[z * stride + stride - 1]).Within(1e-5f));
            Assert.That(west.Select((h, k) => Mathf.Abs(h - Recipe(k % stride, k / stride))).Max(), Is.GreaterThan(0.01f), "detail was added");
        }

        // --- Ground cover and nature --------------------------------------------------------------------

        private static EnvironmentAsset.CoverKind Tufts() => new EnvironmentAsset.CoverKind
        {
            id = "tufts", perSquareMetre = 3f, cover = 1f, patchSize = 20f, minScale = 1f, maxScale = 1f, maxSlope = 60f, clearance = 0.5f, drawDistance = 40f,
        };

        [Test]
        public void GroundCoverStaysOffStreetsBuildingsFieldsAndWater()
        {
            var ground = Hills(kind: (i, j) => i < 30 ? GroundKind.Water : GroundKind.Walkable);
            bool Street(float x, float z) => Mathf.Abs(z - 120f) < 3f;
            bool UnderBuilding(float x, float z) => x > 100f && x < 120f && z > 60f && z < 80f; // a house, or a field's footprint
            var cover = new GroundCover(new[] { Tufts() }, new GroundCover.Rules
            {
                Ground = ground, SeaLevel = -10f, SandAboveSea = 0f, DistanceToRoad = (x, z) => Street(x, z) ? -1f : 10f, UnderBuilding = UnderBuilding,
            });
            var planted = 0;
            for (var cz = 0; cz < 15; cz++)
            for (var cx = 0; cx < 15; cx++)
                foreach (var m in cover.Plant(cx, cz)[0])
                {
                    var x = m.m03;
                    var z = m.m23;
                    planted++;
                    Assert.That(Street(x, z), Is.False, "not on a street");
                    Assert.That(UnderBuilding(x, z), Is.False, "not in a building or a field's rows");
                    Assert.That(ground.KindAt(new Vec3(x, 0f, z)), Is.EqualTo(GroundKind.Walkable), "not on water");
                    Assert.That(m.m13, Is.EqualTo(ground.HeightAt(new Vec3(x, 0f, z)) - 0.03f).Within(1e-3f), "on the ground");
                }
            Assert.That(planted, Is.GreaterThan(1000), "thick where it may grow");
        }

        [Test]
        public void GroundCoverIsTheSameEveryTimeAndThinsWithDistance()
        {
            var rules = new GroundCover.Rules { Ground = Hills(), SeaLevel = -10f };
            var a = new GroundCover(new[] { Tufts() }, rules).Plant(3, 4)[0];
            var b = new GroundCover(new[] { Tufts() }, rules).Plant(3, 4)[0];
            Assert.That(b, Is.EqualTo(a));
            var cover = new GroundCover(new[] { Tufts() }, rules);
            Assert.That(cover.Share(Tufts(), 5f), Is.EqualTo(1f), "full near the camera");
            Assert.That(cover.Share(Tufts(), 30f), Is.InRange(0.01f, 0.99f), "thinning");
            Assert.That(cover.Share(Tufts(), 41f), Is.EqualTo(0f), "none past its distance");
            cover.DistanceScale = 0.5f; // a lower graphics level
            Assert.That(cover.Share(Tufts(), 25f), Is.EqualTo(0f));
        }

        [Test]
        public void NatureVariesButIsTheSameEveryTime()
        {
            var ground = Hills();
            var kind = new EnvironmentAsset.PropKind
            {
                id = "pine", perHectare = 120f, cover = 0.6f, patchSize = 120f, minScale = 1f, maxScale = 1.5f, maxSlope = 60f, clearance = 0f,
                maxTilt = 6f, heightJitter = 0.2f, edgeSoftness = 0.4f, clearings = 0.15f, clearingSize = 30f,
            };
            var world = new EnvironmentScatter.World { Seed = 49, Kinds = new[] { EnvironmentScatter.Rules.From(kind, 0) }, SeaLevel = -10f };
            var a = EnvironmentScatter.Scatter(ground, 0f, 0f, TileSize, world)[0];
            var b = EnvironmentScatter.Scatter(ground, 0f, 0f, TileSize, world)[0];
            Assert.That(b, Is.EqualTo(a), "the same tile grows the same way");
            Assert.That(a.Length, Is.GreaterThan(50));
            var leaning = a.Count(m => Vector3.Angle(m.GetColumn(1), Vector3.up) > 0.5f);
            Assert.That(leaning, Is.GreaterThan(a.Length / 2), "most lean a little");
            Assert.That(a.All(m => Vector3.Angle(m.GetColumn(1), Vector3.up) <= 6.01f), Is.True, "none more than its most");
            var heights = a.Select(m => m.GetColumn(1).magnitude / m.GetColumn(0).magnitude).ToArray();
            Assert.That(heights.Max() - heights.Min(), Is.GreaterThan(0.1f), "some are stretched taller than others");

            // Woodland edges: fewer trees just inside a patch's edge than deep inside it.
            var soft = EnvironmentScatter.Rules.From(kind, 0);
            int Grown(float patchWanted, float band)
            {
                var n = 0;
                for (var k = 0; k < 20000; k++)
                {
                    var x = k * 7.3f % 5000f;
                    var z = k * 13.1f % 5000f;
                    var patch = EnvironmentScatter.Patch(49, kind.patchGroup, x / kind.patchSize, z / kind.patchSize);
                    if (Mathf.Abs(patch - patchWanted) > band) continue;
                    if (EnvironmentScatter.InClump(49, soft, x, z, EnvironmentScatter.Unit(EnvironmentScatter.Hash(9, k, 0, 0)))) n++;
                }
                return n;
            }
            Assert.That(Grown(0.58f, 0.02f), Is.LessThan(Grown(0.1f, 0.02f)), "thinner at the edge than in the middle");
        }

        [Test]
        public void TheGroundAndFoliageShadersCompile()
        {
            foreach (var path in new[] { "Assets/Art/Shaders/Ground_AI.shader", "Assets/Art/Shaders/Foliage_AI.shader" })
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
                Assert.That(shader, Is.Not.Null, path);
                Assert.That(ShaderUtil.ShaderHasError(shader), Is.False, $"{path}: {string.Join("; ", ShaderUtil.GetShaderMessages(shader).Select(m => m.message))}");
                Assert.That(AssetDatabase.GetLabels(shader), Has.Member("AI"), "placeholder art is labelled AI");
            }
        }
    }
}
