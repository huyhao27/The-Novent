using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The hollow inside The Keel has its own light, which gives way to the zone's towards both openings.</summary>
    public static class BellyLight
    {
        // From the middle of the hull towards an opening: the light is gone at End, u.
        private const float End = 24f;
        private const float FadeLength = 10f;
        private const float Margin = 1f;

        /// <summary>0–1.</summary>
        public static float ShareAt(Vector2 position, MapOutline hollow, MapSolid hull)
        {
            if (!hollow.Contains(position) && hollow.Nearest(position.x, position.y, out _, out _) >= Margin)
            {
                return 0f;
            }

            // The openings are at the two ends of the hull's depth.
            var angle = hull.RotationDegrees * Mathf.Deg2Rad;
            var offset = position - hull.Center;
            var along = Mathf.Abs(offset.y * Mathf.Cos(angle) - offset.x * Mathf.Sin(angle));
            return Mathf.SmoothStep(0f, 1f, (End - along) / FadeLength);
        }
    }
}
