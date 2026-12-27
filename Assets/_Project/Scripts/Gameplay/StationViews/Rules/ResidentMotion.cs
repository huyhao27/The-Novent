using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// How a person at rest moves: they breathe, once in ten seconds they gesture, and turn to whoever
    /// comes near. Columns and rows are cells of their sheet.
    /// </summary>
    public static class ResidentMotion
    {
        public const int Columns = 5;
        public const int Rows = 2;

        /// <summary>The legs; the other columns are drawn over them.</summary>
        public const int LegsColumn = 0;

        private const int RestColumn = 1;
        private const int FrontRow = 0;
        private const int BackRow = 1;

        private const float Cycle = 10f;
        private const float FrameSeconds = 0.12f;
        private const float NearRange = 1.5f;

        // Somebody at the same height on screen is still looked at from the front, u.
        private const float BehindMargin = 0.18f;

        private const float BreathDistance = 0.018f;
        private const float BreathRate = 2f;

        private static readonly int[] s_gesture = { 2, 3, 4, 4, 4, 4, 4, 4, 4, 4, 3, 2 };

        /// <param name="shift">Different for every person, so that they do not move together.</param>
        public static int GestureColumn(float time, float shift)
        {
            var round = Mathf.Floor(time / Cycle);
            var start = round * Cycle + 2f + 2f * Mathf.Sin(round * 7f + shift);
            var frame = Mathf.FloorToInt((time - start) / FrameSeconds);
            return frame >= 0 && frame < s_gesture.Length ? s_gesture[frame] : RestColumn;
        }

        /// <summary>How far the upper body is lifted, u on screen.</summary>
        public static float Breath(float time, float shift)
        {
            return BreathDistance * (1f + Mathf.Sin(time * BreathRate + shift));
        }

        /// <summary>Which side they show and whether the picture is mirrored.</summary>
        public static (int Row, bool IsFlipped) Look(Vector2 position, Vector2 walker, bool isRestFlipped)
        {
            if ((walker - position).sqrMagnitude >= NearRange * NearRange)
            {
                return (FrontRow, isRestFlipped);
            }

            var way = IsoView.ToScreen(walker - position);
            return (way.y > BehindMargin ? BackRow : FrontRow, way.x > 0f);
        }
    }
}
