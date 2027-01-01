using UnityEngine;

namespace Novent.UI.Story
{
    /// <summary>
    /// Elonko's test flight round the port (web 164, render/canh-vip.mjs). Places are u on the floor from
    /// its middle.
    /// </summary>
    public static class VipFlight
    {
        public const float LapSeconds = 4f;

        /// <summary>Where the guest's ship waits: outside the floor, beyond dock 3.</summary>
        public static readonly Vector2 Parked = new(7f, -5f);

        private static readonly Vector2 s_loop = new(8.5f, 6f);
        // Lower than this the top of the ship leaves the picture.
        private const float LoopShift = -0.3f;

        /// <summary>The ship at part p (0 to 1) of a flight of so many laps; both ends are the parking place.</summary>
        public static Vector2 At(float p, int laps)
        {
            if (p <= 0f || p >= 1f)
            {
                return Parked;
            }
            var start = Mathf.Atan2(Parked.y, Parked.x);
            // The first and last eighth slide between the parking place and the loop.
            var blend = Mathf.Max(0f, 1f - 8f * Mathf.Min(p, 1f - p));
            return OnLoop(start + p * laps * 2f * Mathf.PI) + (Parked - OnLoop(start)) * blend;
        }

        private static Vector2 OnLoop(float angle)
        {
            var c = Mathf.Cos(angle);
            var s = Mathf.Sin(angle);
            var x = c / s_loop.x;
            var y = s / s_loop.y;
            var radius = 1f / Mathf.Sqrt(x * x + y * y);
            return new Vector2(radius * c + LoopShift, radius * s + LoopShift);
        }
    }
}
