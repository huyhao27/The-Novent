using UnityEngine;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>Where a swept body ended and what it ran into.</summary>
    public readonly struct SweepResult
    {
        // Rounding leaves velocities a hair into the wall they were just slid along.
        private const float IntoWall = 1e-4f;

        public SweepResult(Vector2 position, bool hasHit, Vector2 normal, string solidId)
            : this(position, hasHit, normal, solidId, Vector2.zero)
        {
        }

        public SweepResult(Vector2 position, bool hasHit, Vector2 normal, string solidId, Vector2 otherNormal)
        {
            Position = position;
            HasHit = hasHit;
            Normal = normal;
            SolidId = solidId;
            OtherNormal = otherNormal;
        }

        public Vector2 Position { get; }

        public bool HasHit { get; }

        /// <summary>Out of the last solid touched; velocity into it must be removed.</summary>
        public Vector2 Normal { get; }

        /// <summary>Last solid touched; the edge of the space is "bounds:W", "bounds:E", "bounds:S" or "bounds:N".</summary>
        public string SolidId { get; }

        /// <summary>Out of the solid touched before the last one, in a corner; zero otherwise.</summary>
        public Vector2 OtherNormal { get; }

        /// <summary>Velocity with the part going into the touched solids removed; zero when wedged between two.</summary>
        public Vector2 ClipVelocity(Vector2 velocity)
        {
            if (!HasHit)
            {
                return velocity;
            }

            velocity = RemoveInto(velocity, OtherNormal);
            velocity = RemoveInto(velocity, Normal);
            return Vector2.Dot(velocity, OtherNormal) < -IntoWall ? Vector2.zero : velocity;
        }

        private static Vector2 RemoveInto(Vector2 velocity, Vector2 normal)
        {
            float into = Vector2.Dot(velocity, normal);
            return into < 0f ? velocity - normal * into : velocity;
        }
    }
}
