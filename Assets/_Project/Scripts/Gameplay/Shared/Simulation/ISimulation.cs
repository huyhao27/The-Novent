namespace Novent.Gameplay.Shared.Simulation
{
    /// <summary>
    /// Runs the game rules at a fixed step, apart from rendering. Systems hold plain state; views read
    /// it each frame and blend with InterpolationAlpha. Per machine.
    /// </summary>
    public interface ISimulation
    {
        /// <summary>Seconds per step (0.02).</summary>
        float StepSeconds { get; }

        long Tick { get; }

        /// <summary>Progress from the last step to the next, 0–1.</summary>
        float InterpolationAlpha { get; }

        /// <summary>
        /// Holds every system (single-player menus). Each caller passes its own token, so closing one
        /// menu does not release another's pause.
        /// </summary>
        bool IsPaused { get; }

        void SetPaused(object token, bool isPaused);

        void Add(ISimulationSystem system);

        void Remove(ISimulationSystem system);

        /// <summary>Runs one step now. Used by the driver and by tests and bots that play without frames.</summary>
        void StepOnce();
    }
}
