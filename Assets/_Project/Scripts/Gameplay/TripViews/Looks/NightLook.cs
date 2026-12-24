using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Colours and mesh of the night: dark everywhere except around the player.</summary>
    public static class NightLook
    {
        public static Color Darken(Color color, NightSettings night)
        {
            var dark = Color.Lerp(color, night.Color, night.Darkness);
            dark.a = color.a;
            return dark;
        }

        /// <summary>Darkness 0–1 at a distance from the player on the plane, u.</summary>
        public static float DarknessAt(float distance, NightSettings night)
        {
            return night.Darkness * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(night.LightRadius, night.LightReach, distance));
        }
    }
}
