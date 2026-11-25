using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>The Sicily map's size (ticket 126): deep-sea tiles are not baked, and play stays smooth 13 km from the origin.</summary>
    public class DeepSeaAndCornersTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        // --- Deep-sea tiles --------------------------------------------------------------------------------

        private static TiledGround Map(params TileCoord[] deep) => new TiledGround(0f, 0f, 250f, 4, 4, new FlatGround(1f)) { DeepSea = new HashSet<TileCoord>(deep) };

        /// <summary>Flat ground at one height.</summary>
        private sealed class FlatGround : IGround
        {
            private readonly float _height;
            public FlatGround(float height) => _height = height;
            public float HeightAt(Vec3 p) => _height;
            public GroundKind KindAt(Vec3 p) => GroundKind.Walkable;
            public Vec3 Confine(Vec3 from, Vec3 to) => to;
            public float ReachAlong(Vec3 origin, Vec3 direction, float range) => range;
        }

        [Test]
        public void GroundOnADeepSeaTileIsDeepWaterNotUnloadedAndNothingWaitsForIt()
        {
            var map = Map(new TileCoord(1, 1));
            var onIt = new Vec3(375f, 0f, 375f);
            var elsewhere = new Vec3(625f, 0f, 125f);

            Assert.That(map.KindAt(onIt), Is.EqualTo(GroundKind.Water), "deep water, so nobody walks there");
            Assert.That(map.KindAt(elsewhere), Is.EqualTo(GroundKind.Unloaded), "an ordinary tile not loaded yet still waits");
            Assert.That(map.HeightAt(onIt), Is.EqualTo(1f), "its height is the coarse map's");
            Assert.That(map.IsOnMap(onIt), Is.True, "it is on the map");
        }

        [Test]
        public void ABridgeDeckOverADeepSeaTileIsWalkedOn()
        {
            var map = Map(new TileCoord(1, 1));
            map.Bridges = new[] { new BridgeDeck(new[] { new Vec3(260f, 6f, 375f), new Vec3(490f, 6f, 375f) }, 3f) };

            Assert.That(map.KindAt(new Vec3(375f, 0f, 375f)), Is.EqualTo(GroundKind.Walkable), "the deck");
            Assert.That(map.KindAt(new Vec3(375f, 0f, 440f)), Is.EqualTo(GroundKind.Water), "the sea beside it");
        }

        [Test]
        public void DeepSeaTilesAreNeverAskedFor()
        {
            var map = Map(new TileCoord(1, 1), new TileCoord(2, 1));

            var wanted = map.TilesWithin(new[] { new Vec3(375f, 0f, 375f) }, 600f);

            Assert.That(wanted.Contains(new TileCoord(1, 1)), Is.False);
            Assert.That(wanted.Contains(new TileCoord(2, 1)), Is.False);
            Assert.That(wanted.Contains(new TileCoord(0, 0)), Is.True, "the rest around it are");
            Assert.That(wanted.Count, Is.EqualTo(16 - 2));
        }

        [Test]
        public void TheOverworldAssetRemembersWhichTilesAreDeepSeaAndBuildsGroundThatSaysSo()
        {
            var asset = ScriptableObject.CreateInstance<OverworldAsset>();
            asset.Set(Vector2.zero, 250f, 4, 3, "x", null, null, false, Vector3.zero, 0f, null, null, 4f, 4f, 16f);

            asset.SetDeepSeaTiles(new[] { new TileCoord(3, 2), new TileCoord(0, 0) });

            Assert.That(asset.DeepSeaTiles, Is.EqualTo(new[] { 0, 11 }), "row * tilesX + column, in order");
            Assert.That(asset.IsDeepSea(new TileCoord(3, 2)), Is.True);
            Assert.That(asset.IsDeepSea(new TileCoord(1, 1)), Is.False);
            Object.DestroyImmediate(asset);
        }

        [Test]
        public void TheBakedContinentLeavesOutItsSeaButKeepsEveryTileNearLand()
        {
            var continent = UnityEditor.AssetDatabase.LoadAssetAtPath<OverworldAsset>("Assets/Data/Overworld/Continent.asset");
            Assume.That(continent != null && continent.IsBaked, "the continent is baked");

            var all = continent.TilesX * continent.TilesZ;
            var deep = continent.DeepSeaTiles.Count;
            TestContext.WriteLine($"Continent: {all - deep} baked tiles of {all} ({deep} deep sea).");
            Assert.That(deep, Is.GreaterThan(all / 2), "most of the box is sea");
            Assert.That(all - deep, Is.InRange(1000, 3000), "about 2,000 land and shore tiles (ADR 0028)");
            for (var j = 0; j < continent.TilesZ; j++)
            for (var i = 0; i < continent.TilesX; i++)
                Assert.That(System.IO.File.Exists(continent.TilePath(new TileCoord(i, j))), Is.Not.EqualTo(continent.IsDeepSea(new TileCoord(i, j))), $"tile {i},{j}: baked exactly when it is not deep sea");
            var ground = continent.CreateTiledGround();
            foreach (var place in continent.Settlements)
                Assert.That(ground.DeepSea.Contains(ground.TileAt(new Vec3(place.centre.x, 0f, place.centre.z))), Is.False, $"{place.label} is not on a deep-sea tile");
        }

        // --- Far from the origin ---------------------------------------------------------------------------

        private static SimulationWorld WorldAt(Vec3 at, out float edgeX, out float edgeZ)
        {
            const float cell = 50f;
            const int columns = 440, rows = 340; // 22 x 17 km round the origin
            var heights = Enumerable.Repeat(10f, (columns + 1) * (rows + 1)).ToArray();
            var ground = new HeightmapGround(-11000f, -8500f, cell, columns, rows, heights);
            edgeX = 11000f;
            edgeZ = 8500f;
            var world = new SimulationWorld(new SimulationConfig
            {
                TickRate = 60, PlayerMoveSpeed = 5f, SprintSpeedPercent = 160, MountSpeed = 16f,
                Hub = new HubDefinition { Centre = Vec3.Zero },
                Overworld = new OverworldDefinition { TownRadius = 40f },
                Ground = ground,
                Gates = new[] { new GateDefinition { Id = "den", Name = "Den", Rooms = { new RoomDefinition() } } },
            });
            world.AddPlayer(P, at);
            world.GrantMount(P);
            world.Step(new Dictionary<PlayerId, PlayerCommand>());
            return world;
        }

        [TestCase(10400f, 7900f, -1f, 0f)]
        [TestCase(-10400f, -7900f, 1f, 0f)]
        [TestCase(10400f, -7900f, 0f, 1f)]
        public void WalkingAndRidingAtTheCornersOfTheBoxMoveBySmoothSteps(float x, float z, float dx, float dz)
        {
            var world = WorldAt(new Vec3(x, 10f, z), out _, out _);
            var move = new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(dx, dz) };

            var steps = new List<float>();
            for (var i = 0; i < 120; i++)
            {
                var before = world.GetPlayer(P).Position;
                world.Step(move);
                var after = world.GetPlayer(P).Position;
                steps.Add(new Vec3(after.X - before.X, 0f, after.Z - before.Z).Length);
            }
            var walked = steps.Average();
            Assert.That(walked, Is.EqualTo(5f / 60f).Within(0.001f), "a walking step is 5 m/s of a 60 Hz tick");
            Assert.That(steps.Max() - steps.Min(), Is.LessThan(0.004f), "no step is ragged: float precision at 13 km is about a millimetre");

            world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(0f, 0f, toggleMount: true) });
            Assert.That(world.GetPlayer(P).IsMounted, Is.True);
            steps.Clear();
            for (var i = 0; i < 120; i++)
            {
                var before = world.GetPlayer(P).Position;
                world.Step(move);
                var after = world.GetPlayer(P).Position;
                steps.Add(new Vec3(after.X - before.X, 0f, after.Z - before.Z).Length);
            }
            Assert.That(steps.Average(), Is.EqualTo(16f / 60f).Within(0.002f), "a mount's step is 16 m/s of a tick");
            Assert.That(steps.Max() - steps.Min(), Is.LessThan(0.004f), "and as smooth");
        }

        [Test]
        public void TheSameMoveFromTheSameStartGivesTheSamePlaceTwiceAtTheFarCorner()
        {
            Vec3 Run()
            {
                var world = WorldAt(new Vec3(10400f, 10f, 7900f), out _, out _);
                for (var i = 0; i < 300; i++) world.Step(new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(-0.6f, -0.8f) });
                return world.GetPlayer(P).Position;
            }

            Assert.That(Run(), Is.EqualTo(Run()), "the simulation is deterministic out there too, so a guest's prediction agrees with the host");
        }
    }
}
