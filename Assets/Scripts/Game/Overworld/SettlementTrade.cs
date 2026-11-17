using System;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>What a settlement lives by (ticket 85), from where it stands.</summary>
    public enum SettlementTrade
    {
        /// <summary>Not set: worked out from the place at bake time.</summary>
        Auto,

        /// <summary>Open, flat land: fields, a barn and a granary (ticket 86 adds the fields).</summary>
        Farming,

        /// <summary>By the forest: a sawmill, a woodcutter's yard, log piles and stumps at the forest's edge.</summary>
        Lumber,

        /// <summary>By the mountains or steep ground: a mine in the nearest rock face, ore carts, a smelter, spoil heaps.</summary>
        Mining,

        /// <summary>By the sea, a river or a lake: docks, boats, fish-drying racks and a net shed.</summary>
        Fishing,
    }

    /// <summary>
    /// Works out a settlement's trade from the land round it (ticket 85): how much of it is water, how much is steep
    /// ground, and how much is forest. Each is measured on a ring just outside the place, and the one that stands out
    /// most against its own threshold wins; a place that stands out for none farms.
    /// </summary>
    public static class TradeChooser
    {
        /// <summary>What the chooser reads about the land; each is null for "none anywhere".</summary>
        public sealed class Land
        {
            public Func<float, float, float> HeightAt;
            /// <summary>The sea, a river or a lake.</summary>
            public Func<float, float, bool> IsWater;
            /// <summary>Under a wood's patch, where trees grow.</summary>
            public Func<float, float, bool> IsForest;
            /// <summary>How far past the place's edge the ring reaches, in metres.</summary>
            public float Reach = 150f;
            /// <summary>Ground at least this steep, in degrees, is a rock face (mining).</summary>
            public float SteepDegrees = 30f;
            /// <summary>The share of the ring each needs before it counts at all.</summary>
            public float WaterShare = 0.12f, SteepShare = 0.06f, ForestShare = 0.55f;
        }

        /// <summary>The shares measured on the ring, for logs and tests.</summary>
        public readonly struct Shares
        {
            public readonly float Water, Steep, Forest;
            public Shares(float water, float steep, float forest) { Water = water; Steep = steep; Forest = forest; }
            public override string ToString() => $"water {Water:P0}, steep {Steep:P0}, forest {Forest:P0}";
        }

        public static SettlementTrade Choose(Vector2 centre, float radius, Land land) => Choose(centre, radius, land, out _);

        public static SettlementTrade Choose(Vector2 centre, float radius, Land land, out Shares shares)
        {
            shares = Measure(centre, radius, land);
            var best = SettlementTrade.Farming;
            var score = 1f; // each must reach its threshold
            void Consider(SettlementTrade trade, float share, float threshold)
            {
                if (threshold <= 0f) return;
                var s = share / threshold;
                if (s >= score) { score = s; best = trade; }
            }
            Consider(SettlementTrade.Lumber, shares.Forest, land.ForestShare);
            Consider(SettlementTrade.Mining, shares.Steep, land.SteepShare);
            Consider(SettlementTrade.Fishing, shares.Water, land.WaterShare);
            return best;
        }

        /// <summary>The shares of water, steep ground and (of the dry land) forest on the ring round the place.</summary>
        public static Shares Measure(Vector2 centre, float radius, Land land)
        {
            int all = 0, water = 0, steep = 0, dry = 0, forest = 0;
            const float step = 10f;
            var outer = radius + land.Reach;
            for (var z = -outer; z <= outer; z += step)
            for (var x = -outer; x <= outer; x += step)
            {
                var d = Mathf.Sqrt(x * x + z * z);
                if (d < radius || d > outer) continue;
                var px = centre.x + x;
                var pz = centre.y + z;
                all++;
                if (land.IsWater != null && land.IsWater(px, pz)) { water++; continue; }
                dry++;
                if (IsRockFace(land, px, pz)) steep++;
                else if (land.IsForest != null && land.IsForest(px, pz)) forest++;
            }
            return all == 0 ? default : new Shares(water / (float)all, steep / (float)all, dry == 0 ? 0f : forest / (float)dry);
        }

        /// <summary>How far from the water steep ground must be to count as a rock face rather than a bank, in metres.</summary>
        public const float BankWidth = 15f;

        /// <summary>
        /// Steep ground that is a rock face to mine: at least <see cref="Land.SteepDegrees"/> steep, and not a river's
        /// bank or a cliff over the sea (no water within <see cref="BankWidth"/>).
        /// </summary>
        public static bool IsRockFace(Land land, float x, float z)
        {
            if (land.HeightAt == null || SlopeAt(land.HeightAt, x, z) < land.SteepDegrees) return false;
            if (land.IsWater == null) return true;
            for (var i = 0; i < 8; i++)
            {
                var a = i * Mathf.PI / 4f;
                if (land.IsWater(x + Mathf.Cos(a) * BankWidth, z + Mathf.Sin(a) * BankWidth)) return false;
            }
            return !land.IsWater(x, z);
        }

        /// <summary>The ground's slope at (x, z), in degrees, over two metres each way.</summary>
        public static float SlopeAt(Func<float, float, float> heightAt, float x, float z)
        {
            const float step = 2f;
            var gx = (heightAt(x + step, z) - heightAt(x - step, z)) / (2f * step);
            var gz = (heightAt(x, z + step) - heightAt(x, z - step)) / (2f * step);
            return Mathf.Atan(Mathf.Sqrt(gx * gx + gz * gz)) * Mathf.Rad2Deg;
        }

        /// <summary>How the trade reads in a name: "a lumber town", "a fishing village", "a mining castle town".</summary>
        public static string Describe(SettlementTrade trade, TownStyle style)
        {
            var place = style == TownStyle.Castle ? "castle town" : style == TownStyle.GuildTown ? "town" : "village";
            var word = trade switch
            {
                SettlementTrade.Lumber => "lumber",
                SettlementTrade.Mining => "mining",
                SettlementTrade.Fishing => "fishing",
                SettlementTrade.Farming => "farming",
                _ => null,
            };
            return word == null ? null : $"a {word} {place}";
        }
    }
}
