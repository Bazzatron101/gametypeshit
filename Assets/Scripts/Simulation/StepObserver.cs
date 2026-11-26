namespace HunterSystem.Simulation
{
    /// <summary>
    /// Told when each part of <see cref="SimulationWorld.Step"/> ends, so a test or tool can time the parts with
    /// its own clock (ticket 148). The simulation never reads a clock; with no observer set, nothing is called.
    /// </summary>
    public interface IStepObserver
    {
        /// <summary>A step is starting.</summary>
        void StepStarted();

        /// <summary>The part named <paramref name="phase"/> has just ended.</summary>
        void PhaseDone(string phase);
    }
}
