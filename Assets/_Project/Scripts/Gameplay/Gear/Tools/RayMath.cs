using UnityEngine;

namespace Novent.Gameplay.Gear.Tools
{
    public static class RayMath
    {
        /// <summary>Distance along a unit direction to a circle; 0 when starting inside. False when the ray misses.</summary>
        public static bool TryHitCircle(Vector2 origin, Vector2 direction, Vector2 center, float radius, out float distance)
        {
            distance = 0f;
            var to = center - origin;
            var along = Vector2.Dot(to, direction);
            var side = Mathf.Abs(to.x * direction.y - to.y * direction.x);
            if (side > radius)
            {
                return false;
            }
            var half = Mathf.Sqrt(radius * radius - side * side);
            if (along + half < 0f)
            {
                return false;
            }
            distance = Mathf.Max(0f, along - half);
            return true;
        }
    }
}
