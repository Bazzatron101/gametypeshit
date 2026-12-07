using System;
using System.Collections.Generic;
using HunterSystem.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace HunterSystem.Game
{
    /// <summary>
    /// Ground cover (ticket 173): grass tufts, flowers, small bushes and pebbles scattered thickly round the camera, thinning out with
    /// distance. Worked out in small square chunks as the camera comes near (a few a frame), the same way every time from where each
    /// chunk lies, and never on a street, in a building or a field's crop rows, on water or sand, or on steep ground. Drawn instanced,
    /// one call per kind and chunk, with no shadows.
    /// </summary>
    public sealed class GroundCover
    {
        /// <summary>The side of a chunk, in metres.</summary>
        public const float ChunkSize = 16f;

        private const int MaxPerCall = 1023;

        /// <summary>What a piece of cover may stand on, read on the main thread.</summary>
        public sealed class Rules
        {
            public IGround Ground;
            public float SeaLevel;
            public float SandAboveSea;
            public Func<float, float, float> DistanceToRoad;
            public Func<float, float, bool> UnderBuilding;
            public int Seed = 173;
        }

        private readonly EnvironmentAsset.CoverKind[] _kinds;
        private readonly RenderParams[][] _params;
        private readonly Rules _rules;
        private readonly Dictionary<long, Matrix4x4[][]> _chunks = new Dictionary<long, Matrix4x4[][]>();
        private readonly List<long> _scratch = new List<long>();

        /// <summary>The share of each kind's density and draw distance at this graphics level.</summary>
        public float Density { get; set; } = 1f;
        public float DistanceScale { get; set; } = 1f;

        /// <summary>A new graphics level's density and distance: the chunks are planted again if either changed.</summary>
        public void SetLevel(float density, float distanceScale)
        {
            if (Mathf.Approximately(density, Density) && Mathf.Approximately(distanceScale, DistanceScale)) return;
            Density = density;
            DistanceScale = distanceScale;
            _chunks.Clear();
        }

        /// <summary>Chunks worked out per frame at most, so coming near costs no frame much.</summary>
        public int ChunksPerFrame { get; set; } = 3;

        public GroundCover(EnvironmentAsset.CoverKind[] kinds, Rules rules)
        {
            _kinds = kinds ?? new EnvironmentAsset.CoverKind[0];
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _params = new RenderParams[_kinds.Length][];
            for (var k = 0; k < _kinds.Length; k++)
            {
                var kind = _kinds[k];
                var count = kind?.mesh != null && kind.materials != null ? Mathf.Min(kind.mesh.subMeshCount, kind.materials.Length) : 0;
                _params[k] = new RenderParams[count];
                for (var i = 0; i < count; i++)
                {
                    var material = kind.materials[i];
                    if (material == null || !material.enableInstancing) { _params[k] = new RenderParams[0]; break; }
                    _params[k][i] = new RenderParams(material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
                }
            }
        }

        /// <summary>How many chunks are worked out now, and how many pieces they hold (tests).</summary>
        public int ChunkCount => _chunks.Count;

        public int PieceCount
        {
            get
            {
                var n = 0;
                foreach (var c in _chunks.Values) foreach (var list in c) n += list.Length;
                return n;
            }
        }

        private float Reach
        {
            get
            {
                var reach = 0f;
                foreach (var k in _kinds) if (k != null) reach = Mathf.Max(reach, k.drawDistance * DistanceScale);
                return reach;
            }
        }

        /// <summary>Works out chunks newly in reach, drops those out of it, and draws the rest for the camera at <paramref name="eye"/>.</summary>
        public void Draw(Vector3 eye)
        {
            if (_kinds.Length == 0) return;
            var reach = Reach;
            var cx0 = Mathf.FloorToInt((eye.x - reach) / ChunkSize);
            var cx1 = Mathf.FloorToInt((eye.x + reach) / ChunkSize);
            var cz0 = Mathf.FloorToInt((eye.z - reach) / ChunkSize);
            var cz1 = Mathf.FloorToInt((eye.z + reach) / ChunkSize);

            _scratch.Clear();
            foreach (var key in _chunks.Keys)
            {
                var (cx, cz) = Unkey(key);
                if (cx < cx0 - 1 || cx > cx1 + 1 || cz < cz0 - 1 || cz > cz1 + 1) _scratch.Add(key);
            }
            foreach (var key in _scratch) _chunks.Remove(key);

            var made = 0;
            // Nearest first: a ring at a time out from the camera's chunk.
            var ex = Mathf.FloorToInt(eye.x / ChunkSize);
            var ez = Mathf.FloorToInt(eye.z / ChunkSize);
            var rings = Math.Max(cx1 - ex, Math.Max(ex - cx0, Math.Max(cz1 - ez, ez - cz0)));
            for (var r = 0; r <= rings && made < ChunksPerFrame; r++)
            for (var dz = -r; dz <= r && made < ChunksPerFrame; dz++)
            for (var dx = -r; dx <= r && made < ChunksPerFrame; dx++)
            {
                if (Math.Abs(dx) != r && Math.Abs(dz) != r) continue;
                var key = Key(ex + dx, ez + dz);
                if (_chunks.ContainsKey(key)) continue;
                if (!IsGroundLoaded(ex + dx, ez + dz)) continue;
                _chunks[key] = Plant(ex + dx, ez + dz);
                made++;
            }

            foreach (var pair in _chunks)
            {
                var (cx, cz) = Unkey(pair.Key);
                var centre = new Vector2((cx + 0.5f) * ChunkSize, (cz + 0.5f) * ChunkSize);
                var distance = Mathf.Max(0f, Vector2.Distance(new Vector2(eye.x, eye.z), centre) - ChunkSize * 0.5f);
                for (var k = 0; k < _kinds.Length; k++)
                {
                    var list = pair.Value[k];
                    if (list.Length == 0 || _params[k].Length == 0) continue;
                    var count = Mathf.Min(list.Length, Mathf.CeilToInt(list.Length * Share(_kinds[k], distance)));
                    if (count <= 0) continue;
                    for (var sub = 0; sub < _params[k].Length; sub++)
                        for (var start = 0; start < count; start += MaxPerCall)
                            Graphics.RenderMeshInstanced(_params[k][sub], _kinds[k].mesh, sub, list, Mathf.Min(MaxPerCall, count - start), start);
                }
            }
        }

        /// <summary>The share of a chunk's pieces drawn at <paramref name="distance"/>: all of them near, none past the draw distance.</summary>
        public float Share(EnvironmentAsset.CoverKind kind, float distance)
        {
            var far = kind.drawDistance * DistanceScale;
            var full = far * Mathf.Clamp01(kind.fullWithin);
            if (distance <= full) return 1f;
            if (distance >= far) return 0f;
            return 1f - (distance - full) / Mathf.Max(0.01f, far - full);
        }

        private bool IsGroundLoaded(int cx, int cz)
        {
            if (!(_rules.Ground is TiledGround tiled)) return true;
            var p = new Vec3((cx + 0.5f) * ChunkSize, 0f, (cz + 0.5f) * ChunkSize);
            return tiled.IsLoaded(tiled.TileAt(p));
        }

        /// <summary>
        /// The pieces of each kind in the chunk (<paramref name="cx"/>, <paramref name="cz"/>), in a fixed random order (so drawing the first
        /// share of them thins them evenly). The same every time.
        /// </summary>
        public Matrix4x4[][] Plant(int cx, int cz)
        {
            var result = new Matrix4x4[_kinds.Length][];
            var found = new List<(float order, Matrix4x4 m)>();
            for (var k = 0; k < _kinds.Length; k++)
            {
                found.Clear();
                var kind = _kinds[k];
                if (kind == null || kind.perSquareMetre <= 0f) { result[k] = new Matrix4x4[0]; continue; }
                var count = Mathf.RoundToInt(kind.perSquareMetre * Density * ChunkSize * ChunkSize);
                for (var i = 0; i < count; i++)
                {
                    var h = EnvironmentScatter.Hash(_rules.Seed + k * 7919, cx, cz, i);
                    var x = (cx + EnvironmentScatter.Unit(h)) * ChunkSize;
                    var z = (cz + EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 1, 0, 0))) * ChunkSize;
                    if (EnvironmentScatter.Patch(_rules.Seed, 300 + kind.patchGroup, x / Mathf.Max(1f, kind.patchSize), z / Mathf.Max(1f, kind.patchSize)) > kind.cover) continue;
                    if (!Grows(kind, x, z, out var y)) continue;
                    var yaw = EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 2, 0, 0)) * 2f * Mathf.PI;
                    var scale = kind.minScale + EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 3, 0, 0)) * (kind.maxScale - kind.minScale);
                    var tilt = EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 5, 0, 0)) * 0.15f;
                    var toward = EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 6, 0, 0)) * 2f * Mathf.PI;
                    found.Add((EnvironmentScatter.Unit(EnvironmentScatter.Hash(h, 8, 0, 0)), EnvironmentScatter.Transform(x, y - kind.sink, z, yaw, scale, tilt, toward, 1f)));
                }
                found.Sort((a, b) => a.order.CompareTo(b.order));
                var list = new Matrix4x4[found.Count];
                for (var i = 0; i < list.Length; i++) list[i] = found[i].m;
                result[k] = list;
            }
            return result;
        }

        /// <summary>Whether a piece of <paramref name="kind"/> may stand at (x, z): open, dry, gentle ground off streets, buildings and fields.</summary>
        public bool Grows(EnvironmentAsset.CoverKind kind, float x, float z, out float y)
        {
            var ground = _rules.Ground;
            var p = new Vec3(x, 0f, z);
            y = ground.HeightAt(p);
            if (ground.KindAt(p) != GroundKind.Walkable) return false;
            if (y < _rules.SeaLevel + _rules.SandAboveSea) return false;
            if (_rules.DistanceToRoad != null && _rules.DistanceToRoad(x, z) < kind.clearance) return false;
            if (_rules.UnderBuilding != null && _rules.UnderBuilding(x, z)) return false; // buildings, and fields' and pastures' footprints
            return EnvironmentScatter.SlopeAt(ground, x, z) <= kind.maxSlope;
        }

        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        private static (int x, int z) Unkey(long key) => ((int)(key >> 32), (int)(uint)key);
    }
}
