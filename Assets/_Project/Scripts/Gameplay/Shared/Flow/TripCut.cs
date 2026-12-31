using UnityEngine;

namespace Novent.Gameplay.Shared.Flow
{
    /// <summary>
    /// Beats of the cut between the station and the mooring, seconds on the full timeline (web 164,
    /// chuyen-canh.mjs). Presentation only: each machine plays its own.
    /// </summary>
    public readonly struct TripCut
    {
        /// <summary>From the fourth time in one world on, a way is shortened.</summary>
        public const int ShortenFrom = 4;

        private readonly float _rise;
        private readonly float _full;
        private readonly float _fade;
        private readonly float _gone;

        private TripCut(float start, float swap, float free, float end, float rise, float full, float fade, float gone)
        {
            Start = start;
            Swap = swap;
            Free = free;
            End = end;
            _rise = rise;
            _full = full;
            _fade = fade;
            _gone = gone;
        }

        public float Start { get; }

        /// <summary>The scene changes here, under the full cover.</summary>
        public float Swap { get; }

        /// <summary>Control comes back.</summary>
        public float Free { get; }

        public float End { get; }

        /// <param name="times">How often this way has been taken in this world, this time included.</param>
        public static TripCut Of(bool isOut, int times, bool isReducedMotion)
        {
            if (isReducedMotion)
            {
                return new TripCut(0f, 0.3f, 0.6f, 0.6f, 0f, 0.3f, 0.3f, 0.6f);
            }
            var isShort = times >= ShortenFrom;
            return isOut
                ? new TripCut(isShort ? 1.1f : 0f, 1.25f, 2.1f, isShort ? 2.4f : 2.6f, 1.1f, 1.24f, 1.4f, 1.6f)
                : new TripCut(isShort ? 0.45f : 0f, 1.05f, isShort ? 1.45f : 2.4f, isShort ? 1.45f : 2.4f, 0.9f, 1.04f, 1.2f, 1.4f);
        }

        /// <summary>How much of the gold light covers the screen at this second, 0–1.</summary>
        public float Cover(float time)
        {
            return Mathf.Min(Mathf.Clamp01((time - _rise) / (_full - _rise)), 1f - Mathf.Clamp01((time - _fade) / (_gone - _fade)));
        }
    }
}
