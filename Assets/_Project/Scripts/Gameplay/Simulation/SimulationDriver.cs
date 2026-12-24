using UnityEngine;

namespace Novent.Gameplay.Simulation
{
    /// <summary>Feeds frame time to the simulation. Created once by SimulationModule.</summary>
    // After input sampling, before views read the new state.
    [DefaultExecutionOrder(-50)]
    public sealed class SimulationDriver : MonoBehaviour
    {
        private Simulation _simulation;

        public void Bind(Simulation simulation)
        {
            _simulation = simulation;
        }

        private void Update()
        {
            _simulation?.Advance(Time.deltaTime);
        }
    }
}
