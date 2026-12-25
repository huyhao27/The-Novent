using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Shadows like long fingers that Scrapmaw, hanging before the lit core, throws across its room.</summary>
    public static class FingerShadows
    {
        /// <summary>Drawn over each other from the longest to the shortest, they fade outwards.</summary>
        public const int Layers = 7;

        private const float Root = 1.2f;
        private const float ShortestReach = 1.5f;
        private const float SwayRate = 1.3f;
        private const float Sway = 0.045f;
        private const float TipBend = 0.05f;
        private const float RootWidth = 2.1f;
        private const float MiddleWidth = 1.3f;

        // Angle on the plane, length and width.
        private static readonly Vector3[] s_fingers =
        {
            new Vector3(-2.62f, 7.6f, 0.3f), new Vector3(-2.02f, 5.6f, 0.2f), new Vector3(-1.5f, 6.4f, 0.25f),
            new Vector3(-0.98f, 4.6f, 0.19f), new Vector3(-0.42f, 6.6f, 0.24f), new Vector3(0.22f, 5.2f, 0.22f),
            new Vector3(0.8f, 6f, 0.26f), new Vector3(1.5f, 4.8f, 0.24f), new Vector3(2.15f, 6.2f, 0.26f),
            new Vector3(2.86f, 8.2f, 0.3f), new Vector3(3.45f, 6.4f, 0.22f)
        };

        public static int Count => s_fingers.Length;

        /// <summary>Radians all fingers lean together.</summary>
        public static float SwayAt(float time)
        {
            return Sway * Mathf.Sin(SwayRate * time);
        }

        /// <summary>Fills the list with the convex shape of one finger.</summary>
        /// <param name="layer">1 = shortest.</param>
        public static void Shape(List<Vector2> corners, Vector2 center, int finger, int layer, float sway)
        {
            var data = s_fingers[finger];
            var angle = data.x + sway;
            var reach = ShortestReach + (data.y - ShortestReach) * (0.3f + 0.1f * layer);
            var width = data.z * (0.55f + 0.13f * layer);
            var middle = (Root + reach) / 2f;
            corners.Clear();
            corners.Add(At(center, angle, Root, -RootWidth * width));
            corners.Add(At(center, angle, middle, -MiddleWidth * width));
            corners.Add(At(center, angle + TipBend, reach, 0f));
            corners.Add(At(center, angle, middle, MiddleWidth * width));
            corners.Add(At(center, angle, Root, RootWidth * width));
        }

        private static Vector2 At(Vector2 center, float angle, float along, float side)
        {
            var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            return center + way * along + new Vector2(-way.y, way.x) * side;
        }
    }
}
