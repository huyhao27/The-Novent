using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Low Oxygen is breathed: a breath every 1.8 s, down to one every 0.9 s.</summary>
    public static class OxygenBreath
    {
        public const string Critical = "Critical";
        public const string Emergency = "Emergency";

        private const float CriticalShare = 0.25f;
        private const float EmergencyShare = 0.1f;
        private const float SlowSeconds = 1.8f;
        private const float FastSeconds = 0.9f;

        /// <summary>Null while there is enough, or none at all.</summary>
        public static string LevelOf(float share)
        {
            return share <= 0f || share > CriticalShare ? null : share <= EmergencyShare ? Emergency : Critical;
        }

        /// <summary>Seconds until the next breath.</summary>
        public static float GapAt(float share)
        {
            return Mathf.Lerp(FastSeconds, SlowSeconds, Mathf.InverseLerp(EmergencyShare, CriticalShare, share));
        }
    }
}
