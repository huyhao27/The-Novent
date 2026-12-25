using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Keeps the view inside the picture of the station, whose middle is the world origin.</summary>
    public static class PictureFrame
    {
        /// <param name="half">Half of the picture, u on screen.</param>
        /// <param name="halfView">Half of the view, u on screen.</param>
        /// <param name="topShare">The view may leave the picture at the top by this share of its height.</param>
        public static Vector2 Clamp(Vector2 focus, Vector2 half, Vector2 halfView, float topShare)
        {
            var screen = IsoView.ToScreen(focus);
            var room = Vector2.Max(half - halfView, Vector2.zero);
            screen.x = Mathf.Clamp(screen.x, -room.x, room.x);
            screen.y = Mathf.Clamp(screen.y, -room.y, room.y + halfView.y * 2f * topShare);
            return IsoView.PlaneRight * screen.x + IsoView.PlaneAway * (screen.y / IsoView.Squash);
        }
    }
}
