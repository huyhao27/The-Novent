using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The bright edge of a character on the side of the lamp it stands by, read by Novent/Vertex Toon.</summary>
    public static class RimLight
    {
        private static readonly int s_color = Shader.PropertyToID("_NoventRimColor");
        private static readonly int s_direction = Shader.PropertyToID("_NoventRimDirection");

        /// <param name="toLamp">On the plane.</param>
        public static void Set(Vector2 toLamp, Color color, float strength)
        {
            // The lamp hangs above, so the edge lies a little over the horizontal.
            const float Lift = 0.6f;
            var direction = new Vector3(toLamp.x, Lift, toLamp.y).normalized;
            Shader.SetGlobalVector(s_direction, direction);
            Shader.SetGlobalColor(s_color, color * strength);
        }

        public static void Clear()
        {
            Shader.SetGlobalColor(s_color, Color.clear);
        }
    }
}
