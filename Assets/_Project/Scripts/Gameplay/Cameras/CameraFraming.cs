using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>Screen shape and projection maths of the orthographic camera.</summary>
    public static class CameraFraming
    {
        private const float MinSlope = 0.0001f;

        /// <summary>Part of the screen the picture fills: all of it, or a centred strip on very wide screens.</summary>
        public static Rect Viewport(float screenAspect, float maxAspect)
        {
            if (screenAspect <= maxAspect)
            {
                return new Rect(0f, 0f, 1f, 1f);
            }
            var width = maxAspect / screenAspect;
            return new Rect((1f - width) / 2f, 0f, width, 1f);
        }

        /// <summary>The height never changes, so everyone sees equally far up and down on any screen.</summary>
        public static Vector2 HalfView(float size, float screenAspect, float maxAspect)
        {
            return new Vector2(size * Mathf.Min(screenAspect, maxAspect), size);
        }

        /// <summary>Where a ray meets the play plane (world y = 0).</summary>
        public static bool TryHitPlane(Vector3 origin, Vector3 direction, out Vector2 plane)
        {
            plane = default;
            if (Mathf.Abs(direction.y) < MinSlope)
            {
                return false;
            }
            var distance = -origin.y / direction.y;
            if (distance < 0f)
            {
                return false;
            }
            plane = new Vector2(origin.x + direction.x * distance, origin.z + direction.z * distance);
            return true;
        }

        public static Vector2 Clamp(Vector2 point, Rect? bounds)
        {
            if (!(bounds is Rect area))
            {
                return point;
            }
            return new Vector2(Mathf.Clamp(point.x, area.xMin, area.xMax), Mathf.Clamp(point.y, area.yMin, area.yMax));
        }
    }
}
