using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// Moves the picture so that whoever speaks is not under the dialogue box. The box lies over the lower
    /// part of the screen, with the portrait on the side of the speaker. Limits are in the 1920x1080 frame
    /// the screens are drawn in.
    /// </summary>
    public static class SpeakerFraming
    {
        private const float FrameWidth = 1920f;
        private const float FrameHeight = 1080f;

        // The portrait takes the frame up to here, from its side.
        private const float PortraitWidth = 600f;

        // Feet above this line are clear of the portrait.
        private const float PortraitTop = 420f;

        // Feet below this line are under the box.
        private const float BoxTop = 730f;

        /// <param name="focus">Middle of the screen without this, on the play plane.</param>
        /// <param name="isPortraitLeft">Others stand at the left of the box, the player at the right.</param>
        /// <returns>What to add to the focus.</returns>
        public static Vector2 OffsetOf(Vector2 speaker, Vector2 focus, Vector2 halfView, bool isPortraitLeft)
        {
            // The dialogue's centred frame fits the screen via the Expand canvas scaler.
            var scale = Mathf.Max(FrameWidth * 0.5f / Mathf.Max(0.01f, halfView.x),
                FrameHeight * 0.5f / Mathf.Max(0.01f, halfView.y));
            var way = IsoView.ToScreen(speaker - focus) * scale;
            var x = FrameWidth * 0.5f + way.x;
            var y = FrameHeight * 0.5f - way.y;

            var push = new Vector2(0f, Mathf.Max(0f, y - BoxTop));
            if (y > PortraitTop)
            {
                push.x = isPortraitLeft ? Mathf.Max(0f, PortraitWidth - x) : Mathf.Min(0f, FrameWidth - PortraitWidth - x);
            }

            // The picture goes right and up when the camera goes left and down.
            push /= scale;
            return -IsoView.PlaneRight * push.x - IsoView.PlaneAway * (push.y / IsoView.Squash);
        }
    }
}
