using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Which solids stand between the camera and a point, and the outline of the body they hide.</summary>
    public static class CoverMath
    {
        public const int OutlinePoints = 24;

        /// <summary>The view climbs one u for every u it runs towards the camera, so a tall solid hides further back.</summary>
        public static bool Hides(MapSolid solid, Vector2 place, float height)
        {
            var reach = solid.Height - height;
            if (reach <= 0f)
            {
                return false;
            }

            var from = place - solid.Center;
            var move = -IsoView.PlaneAway * reach;
            return solid.IsCircle ? CrossesCircle(from, move, solid.Radius) : CrossesBox(solid, from, move);
        }

        /// <summary>Outline on screen of an upright body: half of its foot and half of its top. World points.</summary>
        public static int BodyOutline(Vector3[] points, Vector2 place, float radius, float height)
        {
            const int Half = OutlinePoints / 2;
            for (var i = 0; i < OutlinePoints; i++)
            {
                var isTop = i < Half;
                var angle = (isTop ? i : i - 1) * Mathf.PI / (Half - 1);
                var offset = IsoView.PlaneRight * (Mathf.Cos(angle) * radius) + IsoView.PlaneAway * (Mathf.Sin(angle) * radius);
                points[i] = new Vector3(place.x + offset.x, isTop ? height : 0f, place.y + offset.y);
            }

            return OutlinePoints;
        }

        private static bool CrossesCircle(Vector2 from, Vector2 move, float radius)
        {
            var t = Mathf.Clamp01(-Vector2.Dot(from, move) / move.sqrMagnitude);
            return (from + move * t).sqrMagnitude < radius * radius;
        }

        private static bool CrossesBox(MapSolid solid, Vector2 from, Vector2 move)
        {
            var angle = solid.RotationDegrees * Mathf.Deg2Rad;
            var cos = Mathf.Cos(angle);
            var sin = Mathf.Sin(angle);
            var start = new Vector2(from.x * cos + from.y * sin, from.y * cos - from.x * sin);
            var way = new Vector2(move.x * cos + move.y * sin, move.y * cos - move.x * sin);
            var enter = 0f;
            var leave = 1f;
            return Clip(start.x, way.x, solid.Size.x / 2f, ref enter, ref leave) &&
                Clip(start.y, way.y, solid.Size.y / 2f, ref enter, ref leave);
        }

        private static bool Clip(float start, float way, float half, ref float enter, ref float leave)
        {
            if (Mathf.Abs(way) < 1e-6f)
            {
                return Mathf.Abs(start) < half;
            }

            var first = (-half - start) / way;
            var second = (half - start) / way;
            enter = Mathf.Max(enter, Mathf.Min(first, second));
            leave = Mathf.Min(leave, Mathf.Max(first, second));
            return enter < leave;
        }
    }
}
