using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>How clearly the painting of an area of the map shows from a point.</summary>
    public static class PaintedArea
    {
        // Gone this far outside, whole this far outside: two neighbours hardly overlap.
        private const float Gone = 8f;
        private const float Whole = 4f;

        /// <summary>0–1. A place without outlines belongs to the whole map.</summary>
        public static float ShareAt(PaintedPlace place, Vector2 point)
        {
            if (place.Outlines.Length == 0)
            {
                return 1f;
            }

            var depth = float.NegativeInfinity;
            foreach (var outline in place.Outlines)
            {
                depth = Mathf.Max(depth, Depth(outline.Corners, point));
            }

            return Mathf.Clamp01((depth + Gone) / (Gone - Whole));
        }

        /// <summary>u from the edge, negative outside.</summary>
        public static float Depth(Vector2[] corners, Vector2 point)
        {
            var isInside = false;
            var nearest = float.PositiveInfinity;
            for (int i = 0, j = corners.Length - 1; i < corners.Length; j = i++)
            {
                var a = corners[i];
                var b = corners[j];
                if (a.y > point.y != b.y > point.y && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    isInside = !isInside;
                }

                var side = b - a;
                var along = side.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - a, side) / side.sqrMagnitude) : 0f;
                nearest = Mathf.Min(nearest, (a + side * along - point).magnitude);
            }

            return isInside ? nearest : -nearest;
        }
    }
}
