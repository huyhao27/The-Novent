namespace Novent.Gameplay.Shared.Simulation
{
    /// <summary>One module's rules, stepped by ISimulation in SimulationOrder.</summary>
    public interface ISimulationSystem
    {
        /// <summary>A value from SimulationOrder; lower runs first.</summary>
        int Order { get; }

        /// <summary>False skips the step (no trip running, no session open).</summary>
        bool IsRunning { get; }

        void Step(float deltaTime);
    }
}
