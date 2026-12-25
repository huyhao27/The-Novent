using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Turns "this much brighter or darker" into the colour of a sheet that multiplies the picture by twice
    /// its own colour, so a grey half leaves the picture alone.
    /// </summary>
    public static class LightVeil
    {
        private const float Strongest = 2f;
        // Brightness, as painted, from which the sheet can do no more.
        private const float Brightest = 1.4f;
        private const int Steps = 1024;

        // The sheet asks for thousands of points every frame.
        private static readonly float[] s_half = Halves();

        /// <param name="light">Factor per channel on the colours as painted; 1 = unchanged.</param>
        public static Color Of(Color light)
        {
            return new Color(Half(light.r), Half(light.g), Half(light.b), 1f);
        }

        private static float Half(float light)
        {
            var at = Mathf.Clamp(light, 0f, Brightest) * (Steps / Brightest);
            var step = Mathf.Min((int)at, Steps - 1);
            return s_half[step] + (s_half[step + 1] - s_half[step]) * (at - step);
        }

        private static float[] Halves()
        {
            var halves = new float[Steps + 1];
            for (var i = 0; i <= Steps; i++)
            {
                halves[i] = ToGamma(Mathf.Min(ToLinear(i * Brightest / Steps), Strongest) / Strongest);
            }

            return halves;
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
