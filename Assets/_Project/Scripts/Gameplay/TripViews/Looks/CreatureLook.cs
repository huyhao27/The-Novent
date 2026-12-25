using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Which way a painted animal is turned. Pictures show one side only.</summary>
    public static class CreatureLook
    {
        /// <summary>Keeps the last side while the animal faces mostly up or down the screen.</summary>
        public static bool FacesRight(Vector2 facing, bool wasRight, float deadZone)
        {
            var side = Vector2.Dot(facing, IsoView.PlaneRight);
            return Mathf.Abs(side) > deadZone ? side > 0f : wasRight;
        }

        /// <summary>Degrees counter-clockwise that lean the picture towards where the animal swims.</summary>
        /// <param name="share">0–1 of the heading that this species follows.</param>
        public static float HeadingTilt(Vector2 facing, bool isRight, float share, float max)
        {
            var screen = IsoView.ToScreen(facing);
            var climb = Mathf.Atan2(screen.y, Mathf.Abs(screen.x)) * Mathf.Rad2Deg;
            return Mathf.Clamp(climb * share, -max, max) * (isRight ? 1f : -1f);
        }

        public static float ScaleOf(string id, float spread)
        {
            return 1f + spread * (2f * StableHash.Share(id) - 1f);
        }
    }
}
