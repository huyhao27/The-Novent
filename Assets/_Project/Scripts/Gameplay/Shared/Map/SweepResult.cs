using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>Where a swept body ended and what it ran into.</summary>
    public readonly struct SweepResult
    {
        public SweepResult(Vector2 position, bool hasHit, Vector2 normal, string solidId)
        {
            Position = position;
            HasHit = hasHit;
            Normal = normal;
            SolidId = solidId;
        }

        public Vector2 Position { get; }

        public bool HasHit { get; }

        /// <summary>Out of the last solid touched; velocity into it must be removed.</summary>
        public Vector2 Normal { get; }

        public string SolidId { get; }
    }
}
