using System;
using System.Collections.Generic;
using System.Linq;

namespace HunterSystem.Game
{
    /// <summary>How a forge moment landed (ticket 146).</summary>
    public enum ForgeGrade : byte { Miss, Good, Perfect }

    /// <summary>The stages of a craft, in order: heat, the strikes, a second heat for the highest ranks, then the quench.</summary>
    public enum ForgeStageKind : byte { Heat, Strike, Quench }

    /// <summary>
    /// What a forge run is like at one rank (ticket 146): how many strikes, whether there is a second heat, and how close in milliseconds a moment
    /// must land to be Perfect or Good. The rest are the bars' timings. All whole numbers of milliseconds or thousandths, so a run is exact.
    /// </summary>
    public sealed class ForgePlan
    {
        public int Strikes = 4;
        public bool SecondHeat;
        public int PerfectMs = 60;
        public int GoodMs = 140;

        /// <summary>Heat: holding raises the glow from nothing to full in this long; let go it stays put until released (the moment is the release). Release when the glow is on the target.</summary>
        public int HeatFullMs = 2000;
        public int HeatTargetPermille = 700;
        public int HeatLimitMs = 6000;

        /// <summary>Strike: the marker crosses the bar in this long; the target is the middle.</summary>
        public int SweepMs = 1400;

        /// <summary>Quench: the metal cools in this long; the target is when it has cooled to this thousandth.</summary>
        public int QuenchMs = 3000;
        public int QuenchTargetPermille = 750;

        /// <summary>How long a Perfect, Good or Miss shows before the next stage starts.</summary>
        public int PopMs = 600;

        /// <summary>A press this long after a bar has run out still counts as late, not as nothing.</summary>
        public int GraceMs = 200;

        public static ForgePlan Default => new ForgePlan();
    }

    /// <summary>The scoring of a forge run, with no Unity in it (ticket 146).</summary>
    public static class ForgeRun
    {
        /// <summary>The stages of a run, in order.</summary>
        public static IReadOnlyList<ForgeStageKind> Stages(ForgePlan plan)
        {
            var stages = new List<ForgeStageKind> { ForgeStageKind.Heat };
            for (var i = 0; i < plan.Strikes; i++) stages.Add(ForgeStageKind.Strike);
            if (plan.SecondHeat) stages.Add(ForgeStageKind.Heat);
            stages.Add(ForgeStageKind.Quench);
            return stages;
        }

        /// <summary>How many scored moments the run has: one per stage.</summary>
        public static int Moments(ForgePlan plan) => Stages(plan).Count;

        /// <summary>The grade for a moment that landed this many milliseconds from its target; a negative error (no press) is a Miss.</summary>
        public static ForgeGrade Grade(int errorMs, ForgePlan plan) =>
            errorMs < 0 ? ForgeGrade.Miss : errorMs <= plan.PerfectMs ? ForgeGrade.Perfect : errorMs <= plan.GoodMs ? ForgeGrade.Good : ForgeGrade.Miss;

        /// <summary>What a grade is worth: Perfect 100, Good 60, Miss 0.</summary>
        public static int Points(ForgeGrade grade) => grade == ForgeGrade.Perfect ? 100 : grade == ForgeGrade.Good ? 60 : 0;

        /// <summary>The craft's score: the average of its moments, rounded down. Moments not played count as Miss.</summary>
        public static int Score(ForgePlan plan, IReadOnlyList<ForgeGrade> grades)
        {
            var moments = Moments(plan);
            var total = 0;
            for (var i = 0; i < moments && i < grades.Count; i++) total += Points(grades[i]);
            return total / moments;
        }

        /// <summary>The score of a run given each moment's error in milliseconds (negative for a press that never came).</summary>
        public static int Score(ForgePlan plan, IReadOnlyList<int> errorsMs) => Score(plan, errorsMs.Select(e => Grade(e, plan)).ToList());

        /// <summary>How far a heat release was from the target, in milliseconds of holding: the glow's distance from the target at the bar's speed.</summary>
        public static int HeatError(int glowPermille, ForgePlan plan) => Math.Abs(glowPermille - plan.HeatTargetPermille) * plan.HeatFullMs / 1000;

        /// <summary>How far a strike press was from the middle of the sweep, in milliseconds.</summary>
        public static int StrikeError(int pressMs, ForgePlan plan) => Math.Abs(pressMs - plan.SweepMs / 2);

        /// <summary>How far a quench press was from the moment the metal reaches its target, in milliseconds.</summary>
        public static int QuenchError(int pressMs, ForgePlan plan) => Math.Abs(pressMs - plan.QuenchMs * plan.QuenchTargetPermille / 1000);
    }

    /// <summary>
    /// One forge run in progress (ticket 146): fed the time that passed and whether the one key is held, it moves through the stages, grades each
    /// moment and ends with a score. No Unity in it, so a scripted run is exact. Cancelling is possible until the quench starts.
    /// </summary>
    public sealed class ForgeSession
    {
        private readonly List<ForgeStageKind> _stages;
        private readonly List<ForgeGrade> _grades = new List<ForgeGrade>();
        private int _index, _stageMs, _popLeftMs;
        private bool _wasPressed, _heldInHeat;

        public ForgePlan Plan { get; }
        public IReadOnlyList<ForgeGrade> Grades => _grades;

        /// <summary>The glow of the metal, 0 to 1000, in a heat stage.</summary>
        public int GlowPermille { get; private set; }

        public bool Finished { get; private set; }
        public bool Cancelled { get; private set; }

        /// <summary>The grade of the moment just played, while its pop shows; null otherwise.</summary>
        public ForgeGrade? PopGrade => _popLeftMs > 0 && _grades.Count > 0 ? _grades[_grades.Count - 1] : (ForgeGrade?)null;

        /// <summary>Raised on each graded moment: the hook for a sound or a spark.</summary>
        public event Action<ForgeGrade, ForgeStageKind> MomentGraded;

        public ForgeSession(ForgePlan plan)
        {
            Plan = plan ?? ForgePlan.Default;
            _stages = ForgeRun.Stages(Plan).ToList();
        }

        public int StageIndex => Math.Min(_index, _stages.Count - 1);
        public ForgeStageKind Stage => _stages[StageIndex];
        public int StageCount => _stages.Count;

        /// <summary>The score, once the run has finished.</summary>
        public int Score => ForgeRun.Score(Plan, _grades);

        /// <summary>How far across the bar the strike marker is, 0 to 1000.</summary>
        public int SweepPermille => Stage == ForgeStageKind.Strike ? Math.Min(1000, _stageMs * 1000 / Plan.SweepMs) : 0;

        /// <summary>How far the metal has cooled, 0 to 1000, in the quench.</summary>
        public int QuenchPermille => Stage == ForgeStageKind.Quench ? Math.Min(1000, _stageMs * 1000 / Plan.QuenchMs) : 0;

        /// <summary>Whether the run can still be cancelled: until the quench starts.</summary>
        public bool CanCancel => !Finished && !Cancelled && Stage != ForgeStageKind.Quench;

        public void Cancel()
        {
            if (CanCancel) Cancelled = true;
        }

        /// <summary>Advances the run by <paramref name="deltaMs"/> with the key held or not.</summary>
        public void Update(int deltaMs, bool pressed)
        {
            var edge = pressed && !_wasPressed;
            _wasPressed = pressed;
            if (Finished || Cancelled || deltaMs <= 0) return;

            if (_popLeftMs > 0)
            {
                _popLeftMs -= deltaMs;
                if (_popLeftMs > 0) return;
                _popLeftMs = 0;
                if (_grades.Count >= _stages.Count) { Finished = true; return; }
                _index = _grades.Count;
                _stageMs = 0;
                GlowPermille = 0;
                _heldInHeat = false;
                return;
            }

            _stageMs += deltaMs;
            switch (_stages[_index])
            {
                case ForgeStageKind.Heat:
                    if (pressed)
                    {
                        _heldInHeat = true;
                        GlowPermille = Math.Min(1000, GlowPermille + deltaMs * 1000 / Plan.HeatFullMs);
                    }
                    else if (_heldInHeat) { Resolve(ForgeRun.HeatError(GlowPermille, Plan)); break; } // let go: the moment
                    if (!_heldInHeat && _stageMs > Plan.HeatLimitMs) Resolve(-1);
                    else if (_heldInHeat && _stageMs > Plan.HeatLimitMs + Plan.HeatFullMs && _popLeftMs == 0) Resolve(ForgeRun.HeatError(GlowPermille, Plan));
                    break;
                case ForgeStageKind.Strike:
                    if (edge) Resolve(ForgeRun.StrikeError(_stageMs, Plan));
                    else if (_stageMs > Plan.SweepMs + Plan.GraceMs) Resolve(-1);
                    break;
                case ForgeStageKind.Quench:
                    if (edge) Resolve(ForgeRun.QuenchError(_stageMs, Plan));
                    else if (_stageMs > Plan.QuenchMs + Plan.GraceMs) Resolve(-1);
                    break;
            }
        }

        private void Resolve(int errorMs)
        {
            var grade = ForgeRun.Grade(errorMs, Plan);
            _grades.Add(grade);
            _popLeftMs = Math.Max(1, Plan.PopMs);
            MomentGraded?.Invoke(grade, _stages[_index]);
        }
    }
}
