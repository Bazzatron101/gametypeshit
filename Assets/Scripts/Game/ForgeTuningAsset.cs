using HunterSystem.Simulation;
using UnityEngine;

namespace HunterSystem.Game
{
    /// <summary>
    /// The forge minigame's numbers (ticket 146): how many strikes, the second heat and the Perfect and Good windows by recipe rank, and the bars' timings.
    /// A first pass: play a few crafts at each rank and tune here.
    /// </summary>
    [CreateAssetMenu(menuName = "Hunter System/Forge Tuning", fileName = "ForgeTuning")]
    public sealed class ForgeTuningAsset : ScriptableObject
    {
        [System.Serializable]
        public struct RankRow
        {
            [Min(1)] public int strikes;
            public bool secondHeat;
            [Min(1), Tooltip("Within this many milliseconds of the target is Perfect (100)")] public int perfectMs;
            [Min(1), Tooltip("Within this many milliseconds is Good (60); further is a Miss (0)")] public int goodMs;
        }

        [Header("By recipe rank: E to D, C to B, A to S (the piece's rarity decides: Common and Rare, Epic, Legendary)")]
        [SerializeField] private RankRow lowRanks = new RankRow { strikes = 4, secondHeat = false, perfectMs = 60, goodMs = 140 };
        [SerializeField] private RankRow midRanks = new RankRow { strikes = 6, secondHeat = false, perfectMs = 45, goodMs = 110 };
        [SerializeField] private RankRow highRanks = new RankRow { strikes = 8, secondHeat = true, perfectMs = 35, goodMs = 90 };

        [Header("The bars")]
        [SerializeField, Min(200), Tooltip("Holding the bellows takes the glow from nothing to full in this long (ms)")] private int heatFullMs = 2000;
        [SerializeField, Range(100, 900), Tooltip("Where on the glow bar the target sits, in thousandths")] private int heatTargetPermille = 700;
        [SerializeField, Min(200), Tooltip("The strike marker crosses the bar in this long (ms); the target is the middle")] private int sweepMs = 1400;
        [SerializeField, Min(500), Tooltip("The metal cools along the quench bar in this long (ms)")] private int quenchMs = 3000;
        [SerializeField, Range(100, 900), Tooltip("Where on the quench bar the target sits, in thousandths")] private int quenchTargetPermille = 750;
        [SerializeField, Min(100), Tooltip("How long a Perfect, Good or Miss shows before the next stage (ms)")] private int popMs = 600;

        /// <summary>The plan for a piece of this rarity: Common and Rare pieces are the low ranks, Epic the middle, Legendary the high.</summary>
        public ForgePlan PlanFor(Rarity pieceRarity)
        {
            var row = pieceRarity == Rarity.Legendary ? highRanks : pieceRarity == Rarity.Epic ? midRanks : lowRanks;
            return new ForgePlan
            {
                Strikes = row.strikes, SecondHeat = row.secondHeat, PerfectMs = row.perfectMs, GoodMs = Mathf.Max(row.perfectMs, row.goodMs),
                HeatFullMs = heatFullMs, HeatTargetPermille = heatTargetPermille, SweepMs = sweepMs, QuenchMs = quenchMs, QuenchTargetPermille = quenchTargetPermille, PopMs = popMs,
            };
        }
    }
}
