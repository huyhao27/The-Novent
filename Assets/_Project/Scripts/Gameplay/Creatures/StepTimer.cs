using System;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Countdowns and thresholds in fixed steps.</summary>
    public static class StepTimer
    {
        // Far below one step: 0.7 s must be 35 steps, not 36 because of rounding in the sum.
        public const float Tolerance = 1e-4f;

        public static float CountDown(float seconds, float deltaTime)
        {
            var left = seconds - deltaTime;
            return left <= Tolerance ? 0f : left;
        }

        public static bool HasReached(float seconds, float limit)
        {
            return seconds >= limit - Tolerance;
        }
    }
}
