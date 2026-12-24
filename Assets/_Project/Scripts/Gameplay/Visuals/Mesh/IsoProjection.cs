using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>The fixed camera (design: orthographic, pitch 45, yaw 45) that billboards are built for.</summary>
    public static class IsoProjection
    {
        public const float PitchDegrees = 45f;
        public const float YawDegrees = 45f;

        /// <summary>World direction of screen right.</summary>
        public static readonly Vector3 Right = new Vector3(
            Mathf.Cos(YawDegrees * Mathf.Deg2Rad), 0f, -Mathf.Sin(YawDegrees * Mathf.Deg2Rad));

        /// <summary>World direction on the ground that goes up the screen.</summary>
        public static readonly Vector3 Away = new Vector3(
            Mathf.Sin(YawDegrees * Mathf.Deg2Rad), 0f, Mathf.Cos(YawDegrees * Mathf.Deg2Rad));

        /// <summary>True when a plane direction points towards screen left.</summary>
        public static bool PointsLeft(Vector2 direction)
        {
            return direction.x * Right.x + direction.y * Right.z < 0f;
        }
    }
}
