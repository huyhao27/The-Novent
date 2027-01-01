using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Where the marks of the way lie along a path on the floor (art/C/43-chi-duong).</summary>
    public static class TrailPath
    {
        public const float FromFeet = 0.8f;
        public const float Spacing = 0.9f;
        public const float BeforeEnd = 1f;

        // Half the stretch the heading is read from, so marks turn gently at a corner.
        private const float Turn = 0.3f;

        private const float BaseAlpha = 0.55f;
        private const float CalmAlpha = 0.8f;
        private const float WaveSpeed = 3f;
        private const float WaveGap = 5f;

        public readonly struct Mark
        {
            public Mark(Vector2 position, Vector2 heading, float along)
            {
                Position = position;
                Heading = heading;
                Along = along;
            }

            public Vector2 Position { get; }

            /// <summary>Unit direction of the way here.</summary>
            public Vector2 Heading { get; }

            /// <summary>u from the feet.</summary>
            public float Along { get; }
        }

        public static void Lay(IReadOnlyList<Vector2> path, List<Mark> marks)
        {
            marks.Clear();
            var total = 0f;
            for (var i = 1; i < path.Count; i++)
            {
                total += Vector2.Distance(path[i - 1], path[i]);
            }
            for (var i = 0; FromFeet + i * Spacing <= total - BeforeEnd; i++)
            {
                var along = FromFeet + i * Spacing;
                var heading = (At(path, along + Turn) - At(path, along - Turn)).normalized;
                marks.Add(new Mark(At(path, along), heading, along));
            }
        }

        /// <summary>A wave of light runs from the feet to the target; still with reduced motion.</summary>
        public static float Alpha(float along, float time, bool isCalm)
        {
            if (isCalm)
            {
                return CalmAlpha;
            }
            var behind = Mathf.Repeat(time * WaveSpeed - along, WaveGap);
            return BaseAlpha + (1f - BaseAlpha) * Mathf.Max(0f, 1f - Mathf.Min(behind, WaveGap - behind));
        }

        private static Vector2 At(IReadOnlyList<Vector2> path, float along)
        {
            for (var i = 1; i < path.Count; i++)
            {
                var length = Vector2.Distance(path[i - 1], path[i]);
                if (along <= length && length > 0f)
                {
                    return Vector2.Lerp(path[i - 1], path[i], along / length);
                }
                along -= length;
            }
            return path[path.Count - 1];
        }
    }
}
