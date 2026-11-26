using System.Collections.Generic;
using System.Linq;
using HunterSystem.Simulation;
using NUnit.Framework;

namespace HunterSystem.Tests
{
    /// <summary>
    /// Bridges over water (developer playtest, 2026-11-17): the river flows on under a bridge, and the bridge is
    /// a deck that can be walked above it. Off the deck's side is the river.
    /// </summary>
    public class BridgeDeckTest
    {
        private static readonly PlayerId P = new PlayerId(1);

        /// <summary>A 100 m square tile, flat at 5 m, with a river 10 m wide running north-south through x = 45 to 55.</summary>
        private static TiledGround RiverWithBridge()
        {
            const int cells = 50; // 2 m cells
            var heights = Enumerable.Repeat(5f, (cells + 1) * (cells + 1)).ToArray();
            var kinds = new GroundKind[cells * cells];
            for (var z = 0; z < cells; z++)
            for (var x = 0; x < cells; x++)
                kinds[z * cells + x] = x * 2 >= 45 && x * 2 < 55 ? GroundKind.Water : GroundKind.Walkable;
            var ground = new TiledGround(0f, 0f, 100f, 1, 1)
            {
                Bridges = new[] { new BridgeDeck(new[] { new Vec3(30f, 5f, 50f), new Vec3(42f, 8f, 50f), new Vec3(58f, 8f, 50f), new Vec3(70f, 5f, 50f) }, 3f) },
            };
            ground.SetTile(new TileCoord(0, 0), new HeightmapGround(0f, 0f, 2f, cells, cells, heights, kinds));
            return ground;
        }

        [Test]
        public void TheDeckIsWalkedAboveTheRiverAndTheRiverFlowsBesideIt()
        {
            var ground = RiverWithBridge();

            Assert.That(ground.KindAt(new Vec3(50f, 0f, 50f)), Is.EqualTo(GroundKind.Walkable), "on the deck, over the river");
            Assert.That(ground.HeightAt(new Vec3(50f, 0f, 50f)), Is.EqualTo(8f).Within(1e-3f), "at the deck's height");
            Assert.That(ground.KindAt(new Vec3(50f, 0f, 40f)), Is.EqualTo(GroundKind.Water), "beside the bridge, the river");
            Assert.That(ground.HeightAt(new Vec3(50f, 0f, 40f)), Is.EqualTo(5f).Within(1e-3f), "the river's own height");
            Assert.That(ground.HeightAt(new Vec3(36f, 0f, 50f)), Is.EqualTo(6.5f).Within(1e-3f), "half way up the ramp");
            Assert.That(ground.HeightAt(new Vec3(20f, 0f, 50f)), Is.EqualTo(5f).Within(1e-3f), "off the bridge, the ground");
        }

        [Test]
        public void AHunterCrossesTheRiverByTheBridgeButNotBesideIt()
        {
            var config = new SimulationConfig
            {
                TickRate = 60, PlayerMoveSpeed = 5f, Ground = RiverWithBridge(),
                Hub = new HubDefinition { Centre = new Vec3(10f, 0f, 10f) }, Overworld = new OverworldDefinition(),
            };

            var crossing = new SimulationWorld(config);
            crossing.AddPlayer(P, new Vec3(25f, 0f, 50f));
            var east = new Dictionary<PlayerId, PlayerCommand> { [P] = new PlayerCommand(1f, 0f) };
            for (var i = 0; i < 60 * 10; i++) crossing.Step(east);
            Assert.That(crossing.GetPlayer(P).Position.X, Is.GreaterThan(70f), "over the bridge to the far bank");

            var wading = new SimulationWorld(config);
            wading.AddPlayer(P, new Vec3(25f, 0f, 30f));
            for (var i = 0; i < 60 * 10; i++) wading.Step(east);
            Assert.That(wading.GetPlayer(P).Position.X, Is.LessThan(46f), "the river stops a hunter away from the bridge");
        }

        /// <summary>
        /// Ticket 148: the ground looks only at the bridge segments that reach a point's tile. Long winding bridges crossing tile edges,
        /// two overlapping, and a repeated point: at thousands of places the deck is the same as asking every bridge in full.
        /// </summary>
        [Test]
        public void LookingOnlyAtTheSegmentsNearATileGivesTheSameDeckAsLookingAtAll()
        {
            var bridges = new[]
            {
                new BridgeDeck(new[] { new Vec3(10f, 3f, 10f), new Vec3(95f, 6f, 40f), new Vec3(105f, 6f, 40f), new Vec3(105f, 6f, 40f), new Vec3(180f, 9f, 150f), new Vec3(60f, 4f, 190f) }, 4f),
                new BridgeDeck(new[] { new Vec3(0f, 7f, 100f), new Vec3(199f, 7f, 100f) }, 2.5f),
                new BridgeDeck(new[] { new Vec3(99.5f, 2f, 0f), new Vec3(100.5f, 12f, 199f) }, 6f),
            };
            var ground = new TiledGround(0f, 0f, 50f, 4, 4) { Bridges = bridges };

            float? EveryBridge(float x, float z)
            {
                float? best = null;
                foreach (var bridge in bridges)
                {
                    var h = bridge.HeightAt(x, z);
                    if (h.HasValue && (!best.HasValue || h.Value > best.Value)) best = h;
                }
                return best;
            }

            var onSomeDeck = 0;
            for (var z = -2f; z <= 202f; z += 0.7f)
            for (var x = -2f; x <= 202f; x += 0.7f)
            {
                var expected = EveryBridge(x, z);
                if (expected.HasValue) onSomeDeck++;
                Assert.That(ground.DeckAt(new Vec3(x, 0f, z)), Is.EqualTo(expected), $"at {x}, {z}");
            }
            Assert.That(onSomeDeck, Is.GreaterThan(1000), "and the points cover plenty of deck");
        }
    }
}
