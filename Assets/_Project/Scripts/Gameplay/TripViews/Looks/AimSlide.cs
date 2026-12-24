using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>With a long-range tool, pointing near the edge of the screen shows more of what lies there.</summary>
    public static class AimSlide
    {
        private const float StartShare = 0.55f;
        private const float FullShare = 0.9f;

        /// <param name="pointer">Pointer on the plane, relative to the middle of the screen.</param>
        /// <param name="halfView">Half width and height of the picture, u on screen.</param>
        public static Vector2 Of(Vector2 pointer, Vector2 halfView, float max)
        {
            var screen = IsoView.ToScreen(pointer);
            var share = Mathf.Max(Mathf.Abs(screen.x) / halfView.x, Mathf.Abs(screen.y) / halfView.y);
            return pointer.normalized * (max * Mathf.InverseLerp(StartShare, FullShare, share));
        }
    }
}
