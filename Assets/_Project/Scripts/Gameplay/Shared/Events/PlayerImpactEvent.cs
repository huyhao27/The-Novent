using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// A player crashed into something fast enough to count as an impact — the cue for camera shake,
    /// a tumble animation, a thud sound. Cosmetic only (GDD: hitting walls costs no Oxy and does not stun).
    /// Published on the machine simulating that player.
    /// </summary>
    public readonly struct PlayerImpactEvent
    {
        public PlayerImpactEvent(PlayerId player, Vector3 point, Vector2 normal, float impactSpeed)
        {
            Player = player;
            Point = point;
            Normal = normal;
            ImpactSpeed = impactSpeed;
        }

        public PlayerId Player { get; }

        /// <summary>World-space contact point.</summary>
        public Vector3 Point { get; }

        /// <summary>Unit surface normal on the flight plane, pointing from the surface toward the player.</summary>
        public Vector2 Normal { get; }

        /// <summary>Speed into the surface at the moment of impact, u/s.</summary>
        public float ImpactSpeed { get; }
    }
}
