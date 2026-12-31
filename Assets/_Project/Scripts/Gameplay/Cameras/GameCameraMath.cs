using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>Pure framing rules of the game camera, kept apart from the component so tests need no scene.</summary>
    public static class GameCameraMath
    {
        /// <summary>No yaw: screen-up is world +Z (north), so W always flies up the screen.</summary>
        public static Quaternion Rotation(float pitch)
        {
            return Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Camera position that looks at the target from the given pitch and distance.</summary>
        public static Vector3 Position(Vector3 target, float pitch, float distance)
        {
            return target - Rotation(pitch) * Vector3.forward * distance;
        }

        /// <summary>
        /// Normalized viewport for a screen aspect: full screen inside [minAspect, maxAspect], otherwise
        /// centred bars (top/bottom below min, left/right above max). The view height never changes, so a
        /// wider screen shows more to the sides and never less vertically.
        /// </summary>
        public static Rect Viewport(float screenAspect, float minAspect, float maxAspect)
        {
            if (screenAspect < minAspect)
            {
                var height = screenAspect / minAspect;
                return new Rect(0f, (1f - height) * 0.5f, 1f, height);
            }
            if (screenAspect > maxAspect)
            {
                var width = maxAspect / screenAspect;
                return new Rect((1f - width) * 0.5f, 0f, width, 1f);
            }
            return new Rect(0f, 0f, 1f, 1f);
        }
    }
}
