using System;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>How many sounds may play at once and how they make room for each other.</summary>
    [Serializable]
    public sealed class MixSettings
    {
        [Tooltip("Sounds playing at once; music does not count.")]
        public int MaxVoices = 24;

        [Tooltip("Copies of one sound playing at once; the oldest makes room.")]
        public int MaxCopies = 4;

        [Tooltip("The same variant asked for again within this many seconds is one sound.")]
        public float RepeatSeconds = 0.03f;

        [Tooltip("Asked for more often than this per second, a sound is thinned out and halved.")]
        public int CrowdPerSecond = 8;

        [Tooltip("Seconds between two of a crowded sound.")]
        public float CrowdGapSeconds = 0.5f;

        [Tooltip("Random pitch, ± share.")]
        public float PitchSpread = 0.04f;

        [Tooltip("Level of everything else while someone speaks: -6 dB.")]
        public float DuckLevel = 0.501f;
        public float DuckSeconds = 0.06f;
        public float UnduckSeconds = 0.25f;

        [Tooltip("A sound that says the same as a click takes the click's place within this many seconds.")]
        public float ReplaceSeconds = 0.05f;

        [Tooltip("Seconds of fade when a sound has to make room, so it does not click.")]
        public float CutSeconds = 0.008f;

        [Tooltip("Seconds of cross-fade when a loop changes to another variant.")]
        public float LoopSwapSeconds = 0.35f;

        [Tooltip("Seconds a changed volume setting takes.")]
        public float VolumeSeconds = 0.02f;
    }
}
