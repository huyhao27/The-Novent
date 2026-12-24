using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>Cuts a simple polygon, convex or not, into triangles by clipping its ears.</summary>
    public static class MapTriangulator
    {
        /// <summary>Appends three point indices per triangle. Broken input gives fewer triangles, never an endless loop.</summary>
        public static void Triangulate(IReadOnlyList<Vector2> points, List<int> triangles)
        {
            if (points == null)
            {
                throw new ArgumentNullException(nameof(points));
            }
            var left = new List<int>(points.Count);
            var isCounterClockwise = SignedArea(points) >= 0f;
            for (var i = 0; i < points.Count; i++)
            {
                left.Add(isCounterClockwise ? i : points.Count - 1 - i);
            }
            var tried = 0;
            var at = 0;
            while (left.Count >= 3 && tried < left.Count)
            {
                at %= left.Count;
                var before = left[(at + left.Count - 1) % left.Count];
                var tip = left[at];
                var after = left[(at + 1) % left.Count];
                if (!IsEar(points, left, before, tip, after))
                {
                    at++;
                    tried++;
                    continue;
                }
                triangles.Add(before);
                triangles.Add(tip);
                triangles.Add(after);
                left.RemoveAt(at);
                tried = 0;
            }
        }

        public static float SignedArea(IReadOnlyList<Vector2> points)
        {
            var sum = 0f;
            for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
            {
                sum += points[j].x * points[i].y - points[i].x * points[j].y;
            }
            return sum * 0.5f;
        }

        private static bool IsEar(IReadOnlyList<Vector2> points, List<int> left, int before, int tip, int after)
        {
            var a = points[before];
            var b = points[tip];
            var c = points[after];
            var turn = Cross(a, b, c);
            if (turn <= 0f)
            {
                // A straight or doubled point covers nothing and can always go.
                return turn == 0f;
            }
            foreach (var index in left)
            {
                var point = points[index];
                if (index == before || index == tip || index == after || point == a || point == b || point == c)
                {
                    continue;
                }
                if (Cross(a, b, point) >= 0f && Cross(b, c, point) >= 0f && Cross(c, a, point) >= 0f)
                {
                    return false;
                }
            }
            return true;
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c)
        {
            return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        }
    }
}
