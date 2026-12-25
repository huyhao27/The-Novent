using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// With a tool that reaches past the edge of the screen, pointing near that edge slides the view until the
    /// whole reach is in the picture.
    /// </summary>
    public static class AimSlide
    {
        private const float StartShare = 0.55f;
        private const float FullShare = 0.9f;

        /// <param name="aim">Pointer on the plane, relative to the shooter.</param>
        /// <param name="pointer">
        /// Pointer relative to the middle of the screen: it stays put while the view slides, so the slide does
        /// not feed back on itself.
        /// </param>
        /// <param name="halfView">Half width and height of the picture, u on screen.</param>
        /// <param name="reach">How far along the aim must be visible, u.</param>
        public static Vector2 Of(Vector2 aim, Vector2 pointer, Vector2 halfView, float reach, float max)
        {
            var direction = aim.normalized;
            if (direction == Vector2.zero)
            {
                return Vector2.zero;
            }
            var toEdge = 1f / ShareOf(direction, halfView);
            var needed = Mathf.Clamp(reach - toEdge, 0f, max);
            return direction * (needed * Mathf.InverseLerp(StartShare, FullShare, ShareOf(pointer, halfView)));
        }

        // 1 = on the edge of the picture.
        private static float ShareOf(Vector2 offset, Vector2 halfView)
        {
            var screen = IsoView.ToScreen(offset);
            return Mathf.Max(Mathf.Abs(screen.x) / halfView.x, Mathf.Abs(screen.y) / halfView.y);
        }
    }
}
