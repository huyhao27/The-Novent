using System.Collections.Generic;

namespace Novent.Gameplay.Audio
{
    /// <summary>The recordings of each kind of message. Dialogue lines are not here: they are named by Dialogue.csv.</summary>
    public static class VoiceLines
    {
        public const int GroupCount = 8;

        private static readonly string[][] s_groups =
        {
            new[] { "VO_EMB_03", "VO_EMB_04", "VO_EMB_05" },
            new[] { "VO_EMB_06", "VO_EMB_07" },
            new[] { "VO_ING_08", "VO_ING_09" },
            new[] { "VO_ING_10", "VO_ING_11" },
            new[] { "VO_LIN_10", "VO_LIN_11", "VO_LIN_12" },
            new[] { "VO_LIN_13", "VO_LIN_14" },
            new[] { "VO_TIK_05", "VO_TIK_06", "VO_TIK_07" },
            new[] { "VO_TIK_08", "VO_TIK_09", "VO_TIK_10" }
        };

        public static IReadOnlyList<string> Of(LineGroup group)
        {
            return s_groups[(int)group];
        }
    }
}
