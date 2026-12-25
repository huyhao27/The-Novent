using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The floor of a room: a convex shape on the play plane.</summary>
    public sealed class FloorOutline
    {
        private readonly Vector2[] _corners;
        private readonly Vector2 _min;
        private readonly Vector2 _max;

        /// <param name="corners">In order around the floor, either way.</param>
        public FloorOutline(Vector2[] corners)
        {
            _corners = corners;
            _min = corners[0];
            _max = corners[0];
            foreach (var corner in corners)
            {
                _min = Vector2.Min(_min, corner);
                _max = Vector2.Max(_max, corner);
                Middle += corner / corners.Length;
            }
        }

        public Vector2 Middle { get; }

        public int Count => _corners.Length;

        public Vector2 this[int index] => _corners[index % _corners.Length];

        public static FloorOutline Of(Rect floor)
        {
            return new FloorOutline(new[]
            {
                floor.min, new Vector2(floor.xMin, floor.yMax), floor.max, new Vector2(floor.xMax, floor.yMin)
            });
        }

        public bool Contains(Vector2 point)
        {
            return Depth(point) >= 0f;
        }

        /// <summary>u from the nearest wall; negative outside.</summary>
        public float Depth(Vector2 point)
        {
            if (point.x < _min.x || point.y < _min.y || point.x > _max.x || point.y > _max.y)
            {
                return -1f;
            }

            var depth = float.MaxValue;
            for (var i = 0; i < _corners.Length; i++)
            {
                var from = _corners[i];
                var along = this[i + 1] - from;
                var toMiddle = Cross(along, Middle - from);
                depth = Mathf.Min(depth, Cross(along, point - from) * Mathf.Sign(toMiddle) / along.magnitude);
            }

            return depth;
        }

        private static float Cross(Vector2 a, Vector2 b)
        {
            return a.x * b.y - a.y * b.x;
        }
    }
}
