using System;

namespace Novent.Gameplay.Player
{
    /// <summary>Durations counted in whole simulation steps, so timers never drift.</summary>
    internal static class StepCount
    {
        // 0.25 s at 0.02 s is 12.5 steps: rounds up, and float noise must not turn it into 12.
        private const double RoundUpFrom = 0.4999;

        public static int Of(float seconds, float stepSeconds)
        {
            return Math.Max(0, (int)Math.Floor((double)seconds / stepSeconds + (1.0 - RoundUpFrom)));
        }
    }
}
