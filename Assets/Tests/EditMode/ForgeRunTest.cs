using System.Collections.Generic;
using System.Linq;
using HunterSystem.Game;
using HunterSystem.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace HunterSystem.Tests
{
    /// <summary>The forge minigame's scoring and run (ticket 146): all whole milliseconds, nothing random, no Unity in the logic.</summary>
    public class ForgeRunTest
    {
        private static readonly ForgePlan Low = new ForgePlan { Strikes = 4, PerfectMs = 60, GoodMs = 140 };

        /// <summary>A player who presses exactly when asked to, in 10 ms frames.</summary>
        private static ForgeSession Play(ForgePlan plan, System.Func<ForgeSession, bool> held, int maxMs = 120000)
        {
            var session = new ForgeSession(plan);
            for (var t = 0; t < maxMs && !session.Finished && !session.Cancelled; t += 10) session.Update(10, held(session));
            return session;
        }

        private static bool Perfect(ForgeSession s)
        {
            if (s.PopGrade.HasValue) return false;
            switch (s.Stage)
            {
                case ForgeStageKind.Heat: return s.GlowPermille < s.Plan.HeatTargetPermille; // hold up to the mark, then let go
                case ForgeStageKind.Strike: return s.SweepPermille >= 500;
                default: return s.QuenchPermille >= s.Plan.QuenchTargetPermille;
            }
        }

        [Test]
        public void EveryMomentAtTheCentreScoresOneHundredAndEveryMissScoresNothing()
        {
            Assert.That(ForgeRun.Score(Low, Enumerable.Repeat(0, 6).ToList()), Is.EqualTo(100), "4 strikes, a heat and a quench: six moments, all dead centre");
            Assert.That(ForgeRun.Score(Low, Enumerable.Repeat(-1, 6).ToList()), Is.Zero);
            Assert.That(ForgeRun.Score(Low, Enumerable.Repeat(9999, 6).ToList()), Is.Zero, "too far off is a miss too");
        }

        [Test]
        public void TheWindowsAreInclusiveAndAGoodIsWorthSixty()
        {
            Assert.That(ForgeRun.Grade(60, Low), Is.EqualTo(ForgeGrade.Perfect));
            Assert.That(ForgeRun.Grade(61, Low), Is.EqualTo(ForgeGrade.Good));
            Assert.That(ForgeRun.Grade(140, Low), Is.EqualTo(ForgeGrade.Good), "a Good at the window's edge");
            Assert.That(ForgeRun.Grade(141, Low), Is.EqualTo(ForgeGrade.Miss));
            Assert.That(ForgeRun.Points(ForgeGrade.Perfect), Is.EqualTo(100));
            Assert.That(ForgeRun.Points(ForgeGrade.Good), Is.EqualTo(60));
            Assert.That(ForgeRun.Points(ForgeGrade.Miss), Is.Zero);
            Assert.That(ForgeRun.Score(Low, new[] { 140, 140, 140, 140, 140, 140 }), Is.EqualTo(60));
        }

        [Test]
        public void TheScoreIsTheAverageRoundedDownAndUnplayedMomentsAreMisses()
        {
            // 100 + 60 + 60 + 60 + 60 + 100 = 440 over six moments is 73.33
            Assert.That(ForgeRun.Score(Low, new[] { 0, 100, 100, 100, 100, 0 }), Is.EqualTo(73));
            Assert.That(ForgeRun.Score(Low, new[] { 0, 0 }), Is.EqualTo(33), "two Perfects of six");
        }

        [Test]
        public void TheRankTableGivesFourSixAndEightStrikesAndASecondHeatAtTheTop()
        {
            var tuning = ScriptableObject.CreateInstance<ForgeTuningAsset>();
            var low = tuning.PlanFor(Rarity.Rare);
            var mid = tuning.PlanFor(Rarity.Epic);
            var high = tuning.PlanFor(Rarity.Legendary);

            Assert.That((low.Strikes, low.SecondHeat, low.PerfectMs, low.GoodMs), Is.EqualTo((4, false, 60, 140)));
            Assert.That((mid.Strikes, mid.SecondHeat, mid.PerfectMs, mid.GoodMs), Is.EqualTo((6, false, 45, 110)));
            Assert.That((high.Strikes, high.SecondHeat, high.PerfectMs, high.GoodMs), Is.EqualTo((8, true, 35, 90)));
            Assert.That(tuning.PlanFor(Rarity.Common).Strikes, Is.EqualTo(4));
            Assert.That(ForgeRun.Stages(low).Count, Is.EqualTo(6));
            Assert.That(ForgeRun.Stages(mid).Count, Is.EqualTo(8));
            var top = ForgeRun.Stages(high);
            Assert.That(top.Count, Is.EqualTo(11), "heat, eight strikes, a second heat, the quench");
            Assert.That(top.Count(s => s == ForgeStageKind.Heat), Is.EqualTo(2));
            Assert.That(top.Last(), Is.EqualTo(ForgeStageKind.Quench));
            Assert.That(top[9], Is.EqualTo(ForgeStageKind.Heat), "the second heat comes before the quench");
            Object.DestroyImmediate(tuning);
        }

        [Test]
        public void APerfectlyPlayedRunScoresOneHundredAtEveryRank()
        {
            var tuning = ScriptableObject.CreateInstance<ForgeTuningAsset>();
            foreach (var rarity in new[] { Rarity.Common, Rarity.Epic, Rarity.Legendary })
            {
                var plan = tuning.PlanFor(rarity);
                var session = Play(plan, Perfect);
                Assert.That(session.Finished, Is.True, rarity.ToString());
                Assert.That(session.Grades.Count, Is.EqualTo(ForgeRun.Moments(plan)));
                Assert.That(session.Grades.All(g => g == ForgeGrade.Perfect), Is.True, rarity.ToString());
                Assert.That(session.Score, Is.EqualTo(100));
            }
            Object.DestroyImmediate(tuning);
        }

        [Test]
        public void ARunWithNoInputMissesEverythingAndTakesAboutHalfAMinuteOrLess()
        {
            var ms = 0;
            var session = new ForgeSession(Low);
            while (!session.Finished && ms < 120000) { session.Update(10, false); ms += 10; }

            Assert.That(session.Finished, Is.True);
            Assert.That(session.Score, Is.Zero);
            Assert.That(session.Grades.All(g => g == ForgeGrade.Miss), Is.True);
            Assert.That(ms, Is.LessThan(45000));
        }

        [Test]
        public void ALatePressIsGradedByHowLateItWas()
        {
            var plan = new ForgePlan { Strikes = 1, PerfectMs = 60, GoodMs = 140 };
            var late = 0;
            var session = Play(plan, s =>
            {
                if (s.PopGrade.HasValue) return false;
                if (s.Stage == ForgeStageKind.Heat) return s.GlowPermille < plan.HeatTargetPermille;
                if (s.Stage == ForgeStageKind.Strike) { late = s.SweepPermille >= 590 ? 1 : 0; return s.SweepPermille >= 590; } // 140 ms late: still Good
                return s.QuenchPermille >= plan.QuenchTargetPermille;
            });

            Assert.That(late, Is.EqualTo(1));
            Assert.That(session.Grades[1], Is.EqualTo(ForgeGrade.Good), "a strike 140 ms after the middle");
            Assert.That(session.Score, Is.EqualTo((100 + 60 + 100) / 3));
        }

        [Test]
        public void ARunCanBeCancelledUntilTheQuenchAndNotAfter()
        {
            var early = new ForgeSession(Low);
            early.Update(100, false);
            Assert.That(early.CanCancel, Is.True);
            early.Cancel();
            Assert.That(early.Cancelled, Is.True);
            early.Update(5000, true);
            Assert.That(early.Grades, Is.Empty, "a cancelled run goes no further");

            var late = new ForgeSession(Low);
            var guard = 0;
            while (late.Stage != ForgeStageKind.Quench && guard++ < 100000) late.Update(10, Perfect(late));
            Assert.That(late.CanCancel, Is.False);
            late.Cancel();
            Assert.That(late.Cancelled, Is.False, "the quench is the point of no return");
        }

        [Test]
        public void EveryMomentRaisesTheSoundHookWithItsGrade()
        {
            var heard = new List<(ForgeGrade, ForgeStageKind)>();
            var session = new ForgeSession(Low);
            session.MomentGraded += (grade, stage) => heard.Add((grade, stage));
            for (var t = 0; t < 60000 && !session.Finished; t += 10) session.Update(10, Perfect(session));

            Assert.That(heard.Count, Is.EqualTo(6));
            Assert.That(heard.First().Item2, Is.EqualTo(ForgeStageKind.Heat));
            Assert.That(heard.Last().Item2, Is.EqualTo(ForgeStageKind.Quench));
        }
    }
}
