using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Outlines of attack and hazard shapes on the play plane, written into a buffer the caller keeps.</summary>
    public static class OutlineMath
    {
        /// <summary>A buffer this long holds any outline.</summary>
        public const int MaxPoints = 64;

        private const int CirclePoints = 48;
        private const float DegreesPerPoint = 360f / CirclePoints;

        /// <summary>All writers return how many points they wrote.</summary>
        public static int Circle(Vector2[] buffer, Vector2 center, float radius)
        {
            return Arc(buffer, 0, center, radius, 0f, 360f - DegreesPerPoint, CirclePoints);
        }

        /// <summary>Part of a circle from 12 o'clock on screen, clockwise; share 0–1.</summary>
        public static int ScreenArc(Vector2[] buffer, Vector2 center, float radius, float share)
        {
            const float ScreenUp = 45f;
            var sweep = 360f * Mathf.Clamp01(share);
            var points = Mathf.Max(2, Mathf.CeilToInt(sweep / DegreesPerPoint) + 1);
            return Arc(buffer, 0, center, radius, ScreenUp, ScreenUp - sweep, points);
        }

        public static int Strip(Vector2[] buffer, Vector2 from, Vector2 to, float width)
        {
            var along = (to - from).normalized;
            var side = new Vector2(-along.y, along.x) * (width / 2f);
            buffer[0] = from + side;
            buffer[1] = to + side;
            buffer[2] = to - side;
            buffer[3] = from - side;
            return 4;
        }

        public static int Cone(Vector2[] buffer, Vector2 origin, Vector2 direction, float radius, float angleDegrees)
        {
            var middle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            var points = Mathf.Clamp(Mathf.CeilToInt(angleDegrees / DegreesPerPoint) + 1, 2, MaxPoints - 1);
            buffer[0] = origin;
            return Arc(buffer, 1, origin, radius, middle - angleDegrees / 2f, middle + angleDegrees / 2f, points);
        }

        public static int Rectangle(Vector2[] buffer, Rect area)
        {
            buffer[0] = area.min;
            buffer[1] = new Vector2(area.xMax, area.yMin);
            buffer[2] = area.max;
            buffer[3] = new Vector2(area.xMin, area.yMax);
            return 4;
        }

        private static int Arc(Vector2[] buffer, int start, Vector2 center, float radius, float from, float to, int points)
        {
            for (var i = 0; i < points; i++)
            {
                var angle = Mathf.Lerp(from, to, i / (float)(points - 1)) * Mathf.Deg2Rad;
                buffer[start + i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return start + points;
        }
    }
}
