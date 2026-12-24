using System;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>The convex edge of a space on the play plane, counter-clockwise.</summary>
    public sealed class SpaceOutline
    {
        private readonly Vector2 _center;
        private readonly float _cos;
        private readonly float _sin;

        public SpaceOutline(SpacePlan plan)
        {
            _center = plan.Center;
            RotationDegrees = plan.RotationDegrees;
            _cos = Mathf.Cos(plan.RotationDegrees * Mathf.Deg2Rad);
            _sin = Mathf.Sin(plan.RotationDegrees * Mathf.Deg2Rad);
            var x = plan.Size.x * 0.5f;
            var z = plan.Size.y * 0.5f;
            var cut = plan.Chamfer;
            var local = cut > 0f
                ? new[]
                {
                    new Vector2(-x + cut, -z), new Vector2(x - cut, -z), new Vector2(x, -z + cut), new Vector2(x, z - cut),
                    new Vector2(x - cut, z), new Vector2(-x + cut, z), new Vector2(-x, z - cut), new Vector2(-x, -z + cut)
                }
                : new[] { new Vector2(-x, -z), new Vector2(x, -z), new Vector2(x, z), new Vector2(-x, z) };
            Points = Array.ConvertAll(local, ToPlane);
        }

        public Vector2[] Points { get; }

        public float RotationDegrees { get; }

        public Vector2 ToPlane(Vector2 local)
        {
            return _center + TurnToPlane(local);
        }

        public Vector2 TurnToPlane(Vector2 local)
        {
            return new Vector2(local.x * _cos - local.y * _sin, local.x * _sin + local.y * _cos);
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
