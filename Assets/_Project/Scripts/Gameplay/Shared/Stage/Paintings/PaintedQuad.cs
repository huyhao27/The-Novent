using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Places a picture in the world so that it covers a rectangle of the screen. Points are on screen, u from
    /// the spot of the world origin.
    /// </summary>
    public static class PaintedQuad
    {
        // Narrower feet are taken as a point.
        private const float MinWidth = 0.05f;
        // Under feet, but over the rounding of depth.
        private const float FloorHeight = -0.02f;

        public static Vector3 OnFloor(Vector2 screen)
        {
            var plane = IsoView.PlaneRight * screen.x + IsoView.PlaneAway * (screen.y / IsoView.Squash - FloorHeight);
            return new Vector3(plane.x, FloorHeight, plane.y);
        }

        /// <summary>On the upright plane through two points of the ground.</summary>
        public static Vector3 OnWall(Vector2 screen, Vector2 from, Vector2 to)
        {
            var start = IsoView.ToScreen(from).x;
            var share = (screen.x - start) / (IsoView.ToScreen(to).x - start);
            var plane = from + (to - from) * share;
            return new Vector3(plane.x, screen.y / IsoView.Squash - Vector2.Dot(plane, IsoView.PlaneAway), plane.y);
        }

        /// <summary>
        /// The upright plane that sorts right against things around a foot: through its outermost corners on
        /// screen, so whatever stands before the foot is nearer and whatever stands behind it is further.
        /// </summary>
        public static void WallOf(Vector2[] foot, out Vector2 from, out Vector2 to)
        {
            from = foot[0];
            to = foot[0];
            var middle = Vector2.zero;
            foreach (var corner in foot)
            {
                from = IsoView.ToScreen(corner).x < IsoView.ToScreen(from).x ? corner : from;
                to = IsoView.ToScreen(corner).x > IsoView.ToScreen(to).x ? corner : to;
                middle += corner / foot.Length;
            }

            if (IsoView.ToScreen(to - from).x < MinWidth)
            {
                from = middle;
                to = middle + IsoView.PlaneRight;
            }
        }
    }
}
