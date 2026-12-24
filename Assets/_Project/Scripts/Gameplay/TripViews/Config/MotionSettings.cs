using System;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Small movements that make things feel alive and weightless.</summary>
    [Serializable]
    public sealed class MotionSettings
    {
        [Tooltip("Height at which animals float over the play plane, u.")]
        public float CreatureHeight = 0.25f;

        [Tooltip("Body size differs by this share between animals of one kind; the hit size does not.")]
        [Range(0f, 0.5f)] public float CreatureSizeSpread = 0.12f;

        [Tooltip("The animal turns around only once it clearly faces the other side.")]
        [Range(0f, 1f)] public float FlipDeadZone = 0.25f;

        [Tooltip("The animal pictures were painted facing left.")]
        public bool CreatureArtFacesLeft = true;

        [Tooltip("Most a picture leans towards its heading, degrees.")]
        public float MaxHeadingTilt = 40f;
        public float HitFlashSeconds = 0.15f;
        public Color HitFlash = new Color(2f, 2f, 2f, 1f);

        [Tooltip("Player speed for a full thruster plume, u/s.")]
        [Min(0.1f)] public float PlumeSpeed = 6f;
        public float PlumeLength = 0.65f;
        public float DashPlumeScale = 2f;
        public float PlumeWidth = 0.22f;

        [Tooltip("Below this speed the player floats idle, u/s.")]
        public float IdleSpeed = 0.6f;

        [Tooltip("Corridor buoys stand this far apart along both sides, u.")]
        [Min(1f)] public float BuoySpacing = 6f;

        [Tooltip("No buoys on the station side this close to the airlock, u.")]
        [Min(0f)] public float BuoyGap = 4f;
        public float BuoyInset = 0.4f;
    }
}
