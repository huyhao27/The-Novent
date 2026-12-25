using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>The convex edge of a space on the play plane, counter-clockwise.</summary>
    public sealed class SpaceOutline
    {
        public SpaceOutline(Vector2[] points)
        {
            Points = points;
        }

        public SpaceOutline(SpacePlan plan)
            : this(plan.Corners != null && plan.Corners.Length > 2
                ? plan.Corners
                : BoxOf(plan.Center, plan.Size, plan.Chamfer, plan.RotationDegrees))
        {
        }

        public Vector2[] Points { get; }

        public static Vector2[] BoxOf(Vector2 center, Vector2 size, float cut, float rotationDegrees)
        {
            var cos = Mathf.Cos(rotationDegrees * Mathf.Deg2Rad);
            var sin = Mathf.Sin(rotationDegrees * Mathf.Deg2Rad);
            var x = size.x * 0.5f;
            var z = size.y * 0.5f;
            var local = cut > 0f
                ? new[]
                {
                    new Vector2(-x + cut, -z), new Vector2(x - cut, -z), new Vector2(x, -z + cut), new Vector2(x, z - cut),
                    new Vector2(x - cut, z), new Vector2(-x + cut, z), new Vector2(-x, z - cut), new Vector2(-x, -z + cut)
                }
                : new[] { new Vector2(-x, -z), new Vector2(x, -z), new Vector2(x, z), new Vector2(-x, z) };
            return Array.ConvertAll(local, p => center + new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos));
        }

        public bool Contains(Vector2 point)
        {
            for (var i = 0; i < Points.Length; i++)
            {
                if (Side(i, point) < 0f)
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>The part of a segment inside the outline, as fractions of its length.</summary>
        public bool TryClip(Vector2 from, Vector2 to, out float enter, out float leave)
        {
            enter = 0f;
            leave = 1f;
            for (var i = 0; i < Points.Length; i++)
            {
                var start = Side(i, from);
                var end = Side(i, to);
                if (start < 0f && end < 0f)
                {
                    return false;
                }
                if (start < 0f)
                {
                    enter = Mathf.Max(enter, start / (start - end));
                }
                else if (end < 0f)
                {
                    leave = Mathf.Min(leave, start / (start - end));
                }
            }
            return leave > enter;
        }

        // Positive on the inner side of edge i.
        private float Side(int i, Vector2 point)
        {
            var a = Points[i];
            var edge = Points[(i + 1) % Points.Length] - a;
            return edge.x * (point.y - a.y) - edge.y * (point.x - a.x);
        }
    }
}
