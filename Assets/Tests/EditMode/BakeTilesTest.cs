using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Ticket 153: the continent's tiles bake on every core. A block of real tiles round Trapani (the guild town's buildings, roads, a bridge,
    /// the sea) gives the same bytes on one thread and on many, and the same as the last full bake's files.
    /// </summary>
    public class BakeTilesTest
    {
        private const string ContinentPath = "Assets/Data/Overworld/Continent.asset";

        [Test, Timeout(20 * 60 * 1000)]
        public void ManyThreadsBakeTheSameBytesAsOne()
        {
            var continent = AssetDatabase.LoadAssetAtPath<OverworldAsset>(ContinentPath);
            Assume.That(continent != null && continent.IsBaked, "the continent is baked (Hunter System > Overworld > Rebuild Continent Scene)");
            var source = ContinentSetup.SetUp();
            var town = ContinentLayout.GuildTown.Position;
            var centre = new TileCoord(Mathf.FloorToInt((town.x - continent.Origin.x) / continent.TileSize), Mathf.FloorToInt((town.y - continent.Origin.y) / continent.TileSize));
            var block = new HashSet<TileCoord>();
            for (var dz = -2; dz <= 2; dz++)
            for (var dx = -3; dx <= 3; dx++)
                block.Add(new TileCoord(centre.X + dx, centre.Z + dz));

            (Dictionary<TileCoord, byte[]> bytes, OverworldTools.TileBakeResult result, double seconds) Bake(int threads)
            {
                var made = new ConcurrentDictionary<TileCoord, byte[]>();
                var clock = Stopwatch.StartNew();
                var result = OverworldTools.BakeTiles(source, continent.Buildings, threads, showProgress: false, (tile, b) => made[tile] = b, block);
                return (made.ToDictionary(p => p.Key, p => p.Value), result, clock.Elapsed.TotalSeconds);
            }

            var one = Bake(1);
            var many = Bake(Environment.ProcessorCount);
            TestContext.WriteLine(FormattableString.Invariant(
                $"{block.Count} tiles round Trapani ({one.bytes.Count} baked, {one.result.DeepSea.Count} deep sea): {one.seconds:0.0} s on one thread, {many.seconds:0.0} s on {Environment.ProcessorCount} ({one.seconds / Math.Max(many.seconds, 1e-3):0.0} times faster)."));

            Assert.That(one.bytes.Count, Is.GreaterThan(20), "most of the block is land");
            Assert.That(one.result.Blocked, Is.GreaterThan(0), "the town's buildings are in it");
            Assert.That(many.bytes.Keys, Is.EquivalentTo(one.bytes.Keys));
            foreach (var pair in one.bytes) Assert.That(many.bytes[pair.Key], Is.EqualTo(pair.Value), $"{pair.Key}: the same bytes on many threads");
            Assert.That(many.result.DeepSea, Is.EqualTo(one.result.DeepSea), "the same deep sea, in the same order");
            Assert.That((many.result.Baked, many.result.Blocked, many.result.Water, many.result.Climbable), Is.EqualTo((one.result.Baked, one.result.Blocked, one.result.Water, one.result.Climbable)));

            // And the same as the files the last full bake wrote, one tile after another (when they are here).
            var compared = 0;
            foreach (var pair in one.bytes)
            {
                var path = continent.TilePath(pair.Key);
                if (!File.Exists(path)) continue;
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(pair.Value), $"{pair.Key}: the same as the baked file");
                compared++;
            }
            TestContext.WriteLine($"{compared} tiles compared with the baked files.");
        }
    }
}
