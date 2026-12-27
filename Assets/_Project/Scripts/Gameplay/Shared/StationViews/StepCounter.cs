using UnityEngine;

namespace Novent.Gameplay.Shared.StationViews
{
    /// <summary>Follows the legs of somebody walking: the phase of the walk and the moments a foot comes down.</summary>
    public sealed class StepCounter
    {
        // Below this the figure stands, u/s.
        private const float MinSpeed = 0.12f;

        /// <summary>In double steps, 0-1.</summary>
        public float Phase { get; private set; }

        /// <param name="stepRate">Double steps per second at this speed.</param>
        /// <returns>True when a foot touches the ground in this frame.</returns>
        public bool Step(float speed, float stepRate, float deltaTime)
        {
            if (!IsWalking(speed))
            {
                return false;
            }

            var next = Phase + stepRate * deltaTime;
            var isDown = Mathf.FloorToInt(next * 2f) != Mathf.FloorToInt(Phase * 2f);
            Phase = Mathf.Repeat(next, 1f);
            return isDown;
        }

        public static bool IsWalking(float speed)
        {
            return speed >= MinSpeed;
        }
    }
}
