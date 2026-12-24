using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>Constant-acceleration steering, exact at any step length.</summary>
    public static class FlightMath
    {
        private const float Tiny = 1e-6f;

        /// <summary>Moves a velocity towards a target at a fixed rate (u/s²).</summary>
        public static MotionStep Approach(Vector2 velocity, Vector2 target, float rate, float deltaTime)
        {
            var delta = target - velocity;
            var length = delta.magnitude;
            if (length < Tiny)
            {
                return new MotionStep(target, target);
            }
            var arrival = length / rate;
            if (arrival <= deltaTime)
            {
                var share = arrival / deltaTime;
                return new MotionStep(target, (velocity + target) * (0.5f * share) + target * (1f - share));
            }
            var end = velocity + delta * (rate * deltaTime / length);
            return new MotionStep(end, (velocity + end) * 0.5f);
        }

        /// <summary>
        /// One step of flight by the keys. Steering against the drift accelerates harder, but only until
        /// the drift is gone, so turning around is crisp without making the launch faster.
        /// </summary>
        /// <param name="steer">Direction, length 0–1.</param>
        public static MotionStep Steer(Vector2 velocity, Vector2 steer, float maxSpeed, PlayerNumbers numbers, float deltaTime)
        {
            var strength = steer.magnitude;
            if (strength < Tiny)
            {
                return Approach(velocity, Vector2.zero, numbers.Deceleration, deltaTime);
            }
            var direction = steer / strength;
            var target = direction * (Mathf.Min(1f, strength) * maxSpeed);
            var along = Vector2.Dot(velocity, direction);
            if (along >= -Tiny)
            {
                return Approach(velocity, target, numbers.Acceleration, deltaTime);
            }

            var reverseRate = numbers.Acceleration * numbers.ReverseMultiplier;
            var reversing = Approach(velocity, target, reverseRate, deltaTime);
            var alongEnd = Vector2.Dot(reversing.End, direction);
            if (alongEnd <= 0f)
            {
                return reversing;
            }
            var share = -along / (alongEnd - along);
            var first = Approach(velocity, target, reverseRate, deltaTime * share);
            var rest = Approach(first.End, target, numbers.Acceleration, deltaTime * (1f - share));
            return new MotionStep(rest.End, first.Average * share + rest.Average * (1f - share));
        }
    }
}
