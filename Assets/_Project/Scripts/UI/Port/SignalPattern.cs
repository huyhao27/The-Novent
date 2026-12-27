using UnityEngine;

namespace Novent.UI.Port
{
    /// <summary>The signals on the diagnosis board: six steady waves, one of them broken and out of step.</summary>
    public static class SignalPattern
    {
        /// <summary>The waves are described on a strip this wide, 0 = its middle in height.</summary>
        public const float Width = 128f;

        /// <summary>Half the height of the strip.</summary>
        public const float Reach = 24f;

        /// <summary>A broken signal is flat between these two.</summary>
        private const float GapStart = 50f;
        private const float GapEnd = 78f;

        private const float WaveLength = 24f;
        private const float StepBetweenModules = 7f;
        private const float BeatsPerSecond = 2f;

        private static readonly float[] s_heights = { 18f, 13f, 16f, 11f, 15f, 12f };

        private static readonly bool[] s_brokenBeat =
        {
            true, false, false, true, true, true, false, false, false, true, false, true
        };

        /// <param name="module">0-based.</param>
        public static float HeightAt(int module, float x, bool isFaulty)
        {
            if (isFaulty && x > GapStart && x < GapEnd)
            {
                return 0f;
            }
            return s_heights[module % s_heights.Length] * Mathf.Sin((x + module * StepBetweenModules) / WaveLength * 2f * Mathf.PI);
        }

        /// <param name="isSteady">Always lit, for players who asked for less motion or flicker: the wave itself still tells.</param>
        public static bool IsLit(int module, float time, bool isFaulty, bool isSteady)
        {
            if (isSteady)
            {
                return true;
            }
            var beat = Mathf.FloorToInt(time * BeatsPerSecond);
            return isFaulty ? s_brokenBeat[beat % s_brokenBeat.Length] : (beat + module) % 2 == 0;
        }
    }
}
