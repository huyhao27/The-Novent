using UnityEngine;

namespace Novent.Gameplay.Gear.Tools
{
    public static class RayMath
    {
        /// <summary>Distance along the aim ray to a rounded segment.</summary>
        public static bool TryHitCapsule(Vector2 origin, Vector2 direction, Vector2 start, Vector2 end, float radius, out float distance)
        {
            var hitStart = TryHitCircle(origin, direction, start, radius, out var startDistance);
            var hitEnd = TryHitCircle(origin, direction, end, radius, out var endDistance);
            distance = Mathf.Min(hitStart ? startDistance : float.PositiveInfinity,
                hitEnd ? endDistance : float.PositiveInfinity);

            var segment = end - start;
            var length = segment.magnitude;
            if (length <= Mathf.Epsilon)
            {
                return hitStart;
            }
            var axis = segment / length;
            var normal = new Vector2(-axis.y, axis.x);
            var offset = origin - start;
            var across = Vector2.Dot(offset, normal);
            var along = Vector2.Dot(offset, axis);
            if (Mathf.Abs(across) <= radius && along >= 0f && along <= length)
            {
                distance = 0f;
                return true;
            }

            var speedAcross = Vector2.Dot(direction, normal);
            if (Mathf.Abs(across) > radius && across * speedAcross < 0f)
            {
                var time = (Mathf.Sign(across) * radius - across) / speedAcross;
                var crossing = along + Vector2.Dot(direction, axis) * time;
                if (crossing >= 0f && crossing <= length)
                {
                    distance = Mathf.Min(distance, time);
                }
            }
            return !float.IsPositiveInfinity(distance);
        }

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
