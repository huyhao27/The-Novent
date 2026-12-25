using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Effects were tuned by adding screen colours; the renderer adds light. The two agree for one brightness
    /// below, and a dim room is where such light shows. Novent/Painting does the same for painted glows.
    /// </summary>
    public static class AddedLight
    {
        private const float Below = 0.25f;

        /// <summary>The vertex colour for an adding batch that lightens the picture as much as a screen blend would.</summary>
        public static Color Screen(Color color, float alpha)
        {
            return new Color(Channel(color.r * alpha), Channel(color.g * alpha), Channel(color.b * alpha), 1f);
        }

        private static float Channel(float value)
        {
            var lit = Below + (1f - Below) * value;
            return Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(lit) - Mathf.GammaToLinearSpace(Below));
        }
    }
}
