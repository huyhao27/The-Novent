using UnityEngine;

namespace Novent.Gameplay.Shared.Cameras
{
    /// <summary>
    /// Axes of the game's one view angle: orthographic, pitch 45, yaw 45. Plain numbers, so view maths
    /// can use them without a camera.
    /// </summary>
    public static class IsoView
    {
        public const float PitchDegrees = 45f;
        public const float YawDegrees = 45f;

        /// <summary>sin and cos of 45 degrees: how much a ground length or a height shrinks on screen.</summary>
        public const float Squash = 0.70710678f;

        /// <summary>World direction the camera looks along.</summary>
        public static readonly Vector3 Forward = new Vector3(0.5f, -Squash, 0.5f);

        /// <summary>World directions of screen right and screen up.</summary>
        public static readonly Vector3 Right = new Vector3(Squash, 0f, -Squash);

        public static readonly Vector3 Up = new Vector3(0.5f, Squash, 0.5f);

        /// <summary>Plane directions that point right and up on screen.</summary>
        public static readonly Vector2 PlaneRight = new Vector2(Squash, -Squash);

        public static readonly Vector2 PlaneAway = new Vector2(Squash, Squash);

        /// <summary>Where a plane point lies on screen, u from the screen position of the world origin.</summary>
        public static Vector2 ToScreen(Vector2 plane, float height = 0f)
        {
            return new Vector2(
                Vector2.Dot(plane, PlaneRight),
                (Vector2.Dot(plane, PlaneAway) + height) * Squash);
        }

        /// <summary>The plane point that something at this height must stand over to show at the same screen spot.</summary>
        public static Vector2 UnderHeight(Vector2 plane, float height)
        {
            return plane - PlaneAway * height;
        }

        /// <summary>Moves a point along the view without moving it on screen; negative = closer to the camera.</summary>
        public static Vector3 PushBack(Vector3 point, float distance)
        {
            return point + Forward * distance;
        }
    }
}
