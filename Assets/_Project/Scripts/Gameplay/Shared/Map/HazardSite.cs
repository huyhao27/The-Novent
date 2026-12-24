using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>Where a hazard sits and the path it takes.</summary>
    public sealed class HazardSite
    {
        public HazardSite(string id, string profileId, Vector2 start, Vector2 end, float phaseOffset)
        {
            Id = id;
            ProfileId = profileId;
            Start = start;
            End = end;
            PhaseOffset = phaseOffset;
        }

        public string Id { get; }

        public string ProfileId { get; }

        public Vector2 Start { get; }

        public Vector2 End { get; }

        /// <summary>Seconds into its cycle at trip start, so neighbours do not fire together.</summary>
        public float PhaseOffset { get; }
    }
}
