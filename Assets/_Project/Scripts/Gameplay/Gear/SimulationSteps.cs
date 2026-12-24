using System;

namespace Novent.Gameplay.Gear
{
    /// <summary>Durations as whole simulation steps, so a 0.8 s interval is always exactly 40 steps.</summary>
    public static class SimulationSteps
    {
        public static int From(float seconds, float deltaTime)
        {
            return (int)Math.Floor(seconds / (double)deltaTime + 0.5);
        }
    }
}
