using System.Collections.Generic;
using System.Linq;
using HunterSystem.Editor;
using HunterSystem.Game;
using NUnit.Framework;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>
    /// The continent (ticket 45), read straight from its recipe so no bake is needed: every road can be
    /// walked end to end (no water, nothing too steep), bridges carry roads over the sea and rivers, the
    /// towns sit on land, and the crossing from the guild town (Trapani) to Taormina is about as long as ADR 0028 expects.
    /// </summary>
    public class ContinentCrossingTest
    {
        private static OverworldSourceAsset _source;

        [OneTimeSetUp]
        public void SetUp() => _source = ContinentSetup.SetUp();

        private static float Height(Vector2 p) => _source.heights.Sample(p.x, p.y, _source.origin, _source.AreaSize);

        /// <summary>Why <paramref name="p"/> cannot be walked, or null when it can: the bake's rules at about 1 m.</summary>
        private static string Problem(Vector2 p)
        {
            if (_source.heights.IsUnderBridge(p.x, p.y)) return null; // walked on the bridge's deck, over the water
            var h = Height(p);
            if (h < _source.rules.seaLevel) return $"under the sea ({h:0.0} m)";
            if (_source.heights.IsPaintedWater(p.x, p.y, _source.origin, _source.AreaSize)) return "in a river or lake";
            var maxRise = Mathf.Tan(_source.rules.maxWalkableSlopeDegrees * Mathf.Deg2Rad);
            foreach (var d in new[] { Vector2.right, Vector2.up })
            {
                var rise = Mathf.Abs(Height(p + d) - h);
                if (rise > maxRise) return $"too steep ({Mathf.Atan(rise) * Mathf.Rad2Deg:0}°)";
            }
            return null;
        }

        [Test]
        public void EveryRoadCanBeWalkedEndToEnd()
        {
            var problems = new List<string>();
            foreach (var road in ContinentLayout.Roads)
            {
                var steps = ContinentSetup.Walk(road.Points, 2f);
                for (var i = 0; i < steps.Count; i++)
                {
                    var problem = Problem(steps[i]);
                    if (problem == null) continue;
                    problems.Add($"{road.Name} at {i * 2} m ({steps[i].x:0}, {steps[i].y:0}): {problem}");
                    break; // one per road is enough to find it
                }
            }
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        [Test]
        public void BridgesCarryRoadsOverTheRiversTheyCross()
        {
            var bridges = _source.heights.stamps.Where(s => s.kind == HeightStampKind.Bridge).ToList();

            // Roads are found over the heights with the sea closed to them, so a bridge is only ever over a river.
            Assert.That(bridges, Is.Not.Empty, "Sicily's roads cross rivers");
            foreach (var bridge in bridges)
                Assert.That(ContinentLayout.Roads.Any(r => bridge.label.Contains(r.Name)), Is.True, $"{bridge.label} belongs to a road");
        }

        [Test]
        public void TheWaterFlowsUnderEveryBridge()
        {
            var dry = new List<string>();
            foreach (var bridge in _source.heights.stamps.Where(s => s.kind == HeightStampKind.Bridge))
            {
                var wet = ContinentSetup.Walk(bridge.points, 2f).Any(p =>
                    Height(p) < _source.rules.seaLevel || _source.heights.IsPaintedWater(p.x, p.y, _source.origin, _source.AreaSize));
                if (!wet) dry.Add(bridge.label);
            }
            Assert.That(dry, Is.Empty, "a bridge with no water under it (the river or sea is cut): " + string.Join(", ", dry));
        }

        [Test]
        public void EveryBridgeDeckClearsItsWaterAndMeetsItsBanks()
        {
            Vector3 OnRecipe(Vector3 p) => new Vector3(p.x, Height(new Vector2(p.x, p.z)), p.z);
            var decks = OverworldTools.PlanBridges(_source, OnRecipe);
            Assert.That(decks.Count, Is.EqualTo(_source.heights.stamps.Count(s => s.kind == HeightStampKind.Bridge)), "one deck per bridge");
            foreach (var deck in decks)
            {
                foreach (var point in deck.points)
                {
                    var p = new Vector2(point.x, point.z);
                    var ground = Height(p);
                    Assert.That(point.y, Is.GreaterThanOrEqualTo(ground - 1e-3f), $"{deck.label}: the deck is never under the ground");
                    var wet = ground < _source.rules.seaLevel || _source.heights.IsPaintedWater(p.x, p.y, _source.origin, _source.AreaSize);
                    if (wet) Assert.That(point.y, Is.GreaterThanOrEqualTo(Mathf.Max(ground, _source.rules.seaLevel) + OverworldTools.BridgeClearance - 1e-3f), $"{deck.label}: the deck clears the water");
                }
                var wetPoints = deck.points.Where(p => Height(new Vector2(p.x, p.z)) < _source.rules.seaLevel ||
                    _source.heights.IsPaintedWater(p.x, p.z, _source.origin, _source.AreaSize)).ToList();
                if (wetPoints.Count > 1)
                    Assert.That(wetPoints.Max(p => p.y) - wetPoints.Min(p => p.y), Is.LessThan(0.01f), $"{deck.label}: level over the water, never sagging into it");
                foreach (var end in new[] { deck.points[0], deck.points[deck.points.Count - 1] })
                {
                    var p = new Vector2(end.x, end.z);
                    var overWater = Height(p) < _source.rules.seaLevel || _source.heights.IsPaintedWater(p.x, p.y, _source.origin, _source.AreaSize);
                    if (!overWater) Assert.That(end.y - Height(p), Is.LessThan(0.5f), $"{deck.label}: each end on land meets its bank");
                }
                for (var i = 1; i < deck.points.Count; i++)
                {
                    var run = Vector2.Distance(new Vector2(deck.points[i - 1].x, deck.points[i - 1].z), new Vector2(deck.points[i].x, deck.points[i].z));
                    var rise = Mathf.Abs(deck.points[i].y - deck.points[i - 1].y);
                    Assert.That(Mathf.Atan2(rise, run) * Mathf.Rad2Deg, Is.LessThanOrEqualTo(_source.rules.maxWalkableSlopeDegrees + 0.5f), $"{deck.label}: the ramps can be walked");
                }
            }
        }

        [Test]
        public void TownsAndGateSpotsAreOnLand()
        {
            var places = new[] { ContinentLayout.GuildTown }.Concat(ContinentLayout.Settlements).Select(p => (p.Name, p.Position))
                .Concat(ContinentLayout.Gates.Select(g => (g.Name, g.Position)));
            // The bare land, without stamps: a bridge or a town square must not be what holds a place above the sea.
            var bare = new HeightSource
            {
                baseHeight = _source.heights.baseHeight, noiseAmplitude = 0f,
                paintedHeights = _source.heights.paintedHeights, paintedHeightScale = _source.heights.paintedHeightScale,
            };
            var wet = places.Where(p =>
            {
                var w = p.Position; // the sites are put on ground that can be built on when the roads are laid (tickets 123, 124)
                return bare.Sample(w.x, w.y, _source.origin, _source.AreaSize) < _source.rules.seaLevel ||
                       _source.heights.IsPaintedWater(w.x, w.y, _source.origin, _source.AreaSize);
            }).Select(p => p.Name).ToList();
            Assert.That(wet, Is.Empty, "in the sea or a lake: " + string.Join(", ", wet));
        }

        [Test]
        public void TheCrossingIsAboutTwoHoursOnFoot()
        {
            var path = ContinentLayout.CrossingPath();
            var metres = 0f;
            for (var i = 1; i < path.Count; i++) metres += Vector2.Distance(path[i - 1], path[i]);
            var walking = metres / 5f / 60f;   // PlayerTuning: 5 m/s
            var mounted = metres / 16f / 60f;  // ticket 36: 16 m/s
            TestContext.WriteLine($"Trapani to Taormina by road: {metres / 1000f:0.0} km, {walking:0} min walking, {mounted:0} min mounted.");
            // ADR 0028 guessed about 70 minutes from the straight line. The roads wind round Sicily's hills and zig-zag up them so they are never
            // steep (the developer, 2026-11-26), and come to about 35 km: about two hours on foot and 36 minutes mounted. This guards that it stays so.
            Assert.That(walking, Is.InRange(90f, 135f), $"{metres / 1000f:0.0} km is {walking:0} minutes walking; the winding roads came to about 115 (ticket 124)");
        }
    }
}
