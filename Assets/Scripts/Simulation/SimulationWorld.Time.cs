using System;

namespace HunterSystem.Simulation
{
    /// <summary>
    /// The day clock (ticket 141): a whole number of days plus ticks into the day, so regrowth rules can compare days.
    /// It belongs to the host's world and advances with every tick the world is played; guests see the host's time
    /// through snapshots. One day is <see cref="SimulationConfig.DayLengthMinutes"/> minutes of play; a new world starts at 07:00 on day 1.
    /// </summary>
    public sealed partial class SimulationWorld
    {
        private int _day = 1;
        private int _tickOfDay = -1; // -1: not yet set, so it starts at the morning hour

        private int TicksPerDay => Math.Max(1, (int)Math.Round(_config.DayLengthMinutes * 60.0 * _config.TickRate));

        /// <summary>The game day, from 1.</summary>
        public int Day => _day;

        /// <summary>How far into the day it is, in ticks.</summary>
        public int TickOfDay => _tickOfDay < 0 ? StartTickOfDay() : _tickOfDay;

        /// <summary>The time of day, 0 to 24 (7.5 is half past seven in the morning).</summary>
        public float HourOfDay => TickOfDay * 24f / TicksPerDay;

        /// <summary>Days since the world began: other tickets compare these (a gathering spot regrows a day after it was picked).</summary>
        public int GameDay => _day;

        private int StartTickOfDay() => (int)((long)TicksPerDay * Math.Clamp(_config.StartHour, 0, 23) / 24);

        /// <summary>Host only: the clock the host's world was saved at (ticket 141).</summary>
        public void SetWorldTime(int day, int tickOfDay)
        {
            _day = Math.Max(1, day);
            _tickOfDay = Math.Clamp(tickOfDay, 0, TicksPerDay - 1);
        }

        private void AdvanceDayClock()
        {
            var tick = TickOfDay + 1;
            if (tick >= TicksPerDay)
            {
                tick = 0;
                _day++;
            }
            _tickOfDay = tick;
        }
    }
}
