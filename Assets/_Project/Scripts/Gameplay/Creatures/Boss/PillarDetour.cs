using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Way around one round pillar, so a chase does not get stuck against it.</summary>
    public static class PillarDetour
    {
        /// <param name="radius">Pillar and body together; 0 = nothing in the way.</param>
        /// <returns>Unit direction: straight at the target, or along the nearer side of the pillar.</returns>
        public static Vector2 Direction(Vector2 from, Vector2 target, Vector2 pillar, float radius)
        {
            var way = target - from;
            var distance = way.magnitude;
            if (distance <= 0f)
            {
                return Vector2.zero;
            }
            var straight = way / distance;
            var toPillar = pillar - from;
            var along = Vector2.Dot(toPillar, straight);
            var aside = toPillar.x * straight.y - toPillar.y * straight.x;
            if (along <= 0f || along >= distance || Mathf.Abs(aside) >= radius)
            {
                return straight;
            }
            var gap = toPillar.magnitude;
            var angle = Mathf.Asin(Mathf.Min(1f, radius / gap)) * (aside >= 0f ? 1f : -1f);
            var cos = Mathf.Cos(angle);
            var sin = Mathf.Sin(angle);
            return new Vector2(toPillar.x * cos - toPillar.y * sin, toPillar.x * sin + toPillar.y * cos) / gap;
        }
    }
}
