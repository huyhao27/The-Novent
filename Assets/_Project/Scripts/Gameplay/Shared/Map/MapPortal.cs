using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>An area that leads to another space after holding E.</summary>
    public sealed class MapPortal
    {
        public MapPortal(string id, string toSceneId, Rect area, float holdSeconds)
        {
            Id = id;
            ToSceneId = toSceneId;
            Area = area;
            HoldSeconds = holdSeconds;
        }

        public string Id { get; }

        public string ToSceneId { get; }

        public Rect Area { get; }

        public float HoldSeconds { get; }
    }
}
