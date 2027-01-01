using UnityEngine;

namespace Novent.Gameplay.Shared.Flow
{
    /// <summary>
    /// Beats of the cut between the station and the mooring, seconds on the full timeline (web 164,
    /// chuyen-canh.mjs). Presentation only: each machine plays its own.
    /// </summary>
    public struct TripCut
    {
        /// <summary>From the fourth time in one world on, a way is shortened.</summary>
        public const int ShortenFrom = 4;

        private readonly float _rise;
        private readonly float _full;
        private readonly float _fade;
        private readonly float _gone;

        private TripCut(float start, float swap, float free, float end, float rise, float full, float fade, float gone,
            bool isOut, bool isCalm, bool isAtDoor)
        {
            IsOut = isOut;
            IsCalm = isCalm;
            IsAtDoor = isAtDoor;
            Time = 0f;
            Start = start;
            Swap = swap;
            Free = free;
            End = end;
            _rise = rise;
            _full = full;
            _fade = fade;
            _gone = gone;
        }

        /// <summary>The cut on this machine right now with its second, for the views; null between cuts.</summary>
        public static TripCut? Playing { get; set; }

        /// <summary>
        /// This machine's player is still on the way out: their Oxy waits, as the web's whole simulation does.
        /// Nobody else waits for them.
        /// </summary>
        public static bool HoldsPlayer => Playing is { IsOut: true } cut && cut.Time < cut.Free;

        public bool IsOut { get; }

        /// <summary>Reduced motion: only the light.</summary>
        public bool IsCalm { get; }

        /// <summary>There is a door to sink into: always on the way out.</summary>
        public bool IsAtDoor { get; }

        /// <summary>The second of a playing cut.</summary>
        public float Time { get; private set; }

        public float Start { get; }

        /// <summary>The scene changes here, under the full cover.</summary>
        public float Swap { get; }

        /// <summary>Control comes back.</summary>
        public float Free { get; }

        public float End { get; }

        /// <param name="times">How often this way has been taken in this world, this time included.</param>
        /// <param name="isAtDoor">Coming home: whether the player is over the door. Away from it, as with the
        /// button or a beacon, there is nothing to sink into.</param>
        public static TripCut Of(bool isOut, int times, bool isReducedMotion, bool isAtDoor = true)
        {
            if (isReducedMotion)
            {
                return new TripCut(0f, 0.3f, 0.6f, 0.6f, 0f, 0.3f, 0.3f, 0.6f, isOut, true, isAtDoor);
            }
            var isShort = times >= ShortenFrom;
            if (isOut)
            {
                return new TripCut(isShort ? 1.1f : 0f, 1.25f, 2.1f, isShort ? 2.4f : 2.6f, 1.1f, 1.24f, 1.4f, 1.6f, true, false, true);
            }
            var start = !isAtDoor ? 0.9f : isShort ? 0.45f : 0f;
            return new TripCut(start, 1.05f, isShort ? 1.45f : 2.4f, isShort ? 1.45f : 2.4f, 0.9f, 1.04f, 1.2f, 1.4f, false, false, isAtDoor);
        }

        public TripCut At(float time)
        {
            var moment = this;
            moment.Time = time;
            return moment;
        }

        /// <summary>How far the player has sunk into the door outside, 0–1.</summary>
        public float Sink
        {
            get
            {
                if (IsCalm || !IsAtDoor)
                {
                    return 0f;
                }
                return IsOut
                    ? Time < Swap ? 0f : 1f - Smooth(Share(1.4f, 2.1f))
                    : Time < Swap ? Smooth(Share(0f, 0.9f)) : 0f;
            }
        }

        /// <summary>How far the cut holds the leaves of the door outside open; null leaves them to the rules.</summary>
        public float? Leaves
        {
            get
            {
                if (IsCalm || !IsAtDoor || (IsOut ? Time < Swap : Time >= Swap))
                {
                    return null;
                }
                return IsOut ? 1f - Share(2.1f, 2.5f) : 1f - Share(0.45f, 0.9f);
            }
        }

        /// <summary>The airlock inside at this second; null draws the room as usual.</summary>
        public HatchPose? Hatch
        {
            get
            {
                if (IsCalm || (IsOut ? Time >= Swap : Time < Swap))
                {
                    return null;
                }
                if (IsOut)
                {
                    var rise = Share(0.55f, 1.1f);
                    return new HatchPose(HatchPose.Top * rise * rise, Share(0f, 0.5f), Share(0.5f, 1.1f), Share(0f, 0.3f), 1f);
                }
                return new HatchPose(HatchPose.Top * (1f - Smooth(Share(1.15f, 1.85f))), 1f - Share(1.9f, 2.4f),
                    Share(1.7f, 2.2f) % 1f, 1f - Share(1.9f, 2.2f), 1f - Share(2.2f, 2.4f));
            }
        }

        /// <summary>How much of the gold light covers the screen at this second, 0–1.</summary>
        public float Cover(float time)
        {
            return Mathf.Min(Mathf.Clamp01((time - _rise) / (_full - _rise)), 1f - Mathf.Clamp01((time - _fade) / (_gone - _fade)));
        }

        private float Share(float from, float to)
        {
            return Mathf.Clamp01((Time - from) / (to - from));
        }

        private static float Smooth(float share)
        {
            return share * share * (3f - 2f * share);
        }
    }

    /// <summary>The lid of the airlock and the one under it at one moment.</summary>
    public readonly struct HatchPose
    {
        /// <summary>How high above the floor they are gone through the lid, u.</summary>
        public const float Top = 3.6f;

        public HatchPose(float height, float orange, float steam, float open, float lid)
        {
            Height = height;
            Orange = orange;
            Steam = steam;
            Open = open;
            Lid = lid;
        }

        public float Height { get; }

        public float Orange { get; }

        public float Steam { get; }

        /// <summary>The leaves of the lid, 0 shut to 1 open.</summary>
        public float Open { get; }

        /// <summary>How solid the whole lid is.</summary>
        public float Lid { get; }
    }
}
