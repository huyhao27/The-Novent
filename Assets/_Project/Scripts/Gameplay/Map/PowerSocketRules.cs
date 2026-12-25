using System;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Map
{
    /// <summary>Numbers of the posts that open powered doors, from ThamSoDon.csv.</summary>
    public sealed class PowerSocketRules
    {
        private const string Table = "PowerSocket";
        private const string Row = "c1";

        public PowerSocketRules(IContentDatabase content)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            HoldSeconds = content.Number(Table, Row, "HoldDuration");
            UseRange = content.Number(Table, Row, "UseRange");
            SlideDelay = content.Number(Table, Row, "SlideDelay");
            SlideSeconds = content.Number(Table, Row, "SlideDuration");
        }

        public float HoldSeconds { get; }

        /// <summary>From the middle of the post, u. The post is solid, so nobody stands on it.</summary>
        public float UseRange { get; }

        /// <summary>From powering the post to the door starting to move.</summary>
        public float SlideDelay { get; }

        public float SlideSeconds { get; }

        /// <summary>How far the door has slid this long after it was powered, 0-1.</summary>
        public float OpenShare(float seconds)
        {
            float share = SlideSeconds > 0f ? (seconds - SlideDelay) / SlideSeconds : seconds >= SlideDelay ? 1f : 0f;
            return Math.Clamp(share, 0f, 1f);
        }
    }
}
