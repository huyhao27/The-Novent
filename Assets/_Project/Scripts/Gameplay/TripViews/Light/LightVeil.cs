using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Turns "this much brighter or darker" into the colour of a sheet that multiplies the picture by twice
    /// its own colour, so a grey half leaves the picture alone.
    /// </summary>
    public static class LightVeil
    {
        private const float Strongest = 2f;

        /// <param name="light">Factor per channel on the colours as painted; 1 = unchanged.</param>
        public static Color Of(Color light)
        {
            return new Color(Half(light.r), Half(light.g), Half(light.b), 1f);
        }

        private static float Half(float light)
        {
            return ToGamma(Mathf.Clamp(ToLinear(light), 0f, Strongest) / Strongest);
        }

        /// <summary>The curve of sRGB, also above 1.</summary>
        public static float ToLinear(float value)
        {
            return value <= 0.04045f ? value / 12.92f : Mathf.Pow((value + 0.055f) / 1.055f, 2.4f);
        }

        public static float ToGamma(float value)
        {
            return value <= 0.0031308f ? value * 12.92f : 1.055f * Mathf.Pow(value, 1f / 2.4f) - 0.055f;
        }
    }
}
