using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Lamps that go on and off in a fixed rhythm.</summary>
    public static class BlinkMath
    {
        private const float WreckPeriod = 2.4f;
        private const float WreckFirst = 0.5f;
        private const float WreckSecondFrom = 0.7f;
        private const float WreckSecondTo = 1.1f;
        private const float MarkPeriod = 2f;
        private const float MarkOn = 1f;

        public static bool IsOn(float time, float period, float onSeconds)
        {
            return Mathf.Repeat(time, period) < onSeconds;
        }

        /// <summary>The mark over Cinder's entrance: one second on, one off.</summary>
        public static bool IsMarkOn(float time)
        {
            return IsOn(time, MarkPeriod, MarkOn);
        }

        /// <summary>An emergency lamp far below: two flashes and a pause.</summary>
        public static bool IsWreckOn(float time)
        {
            var now = Mathf.Repeat(time, WreckPeriod);
            return now < WreckFirst || (now > WreckSecondFrom && now < WreckSecondTo);
        }
    }
}
