using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What a body does on top of its painted pose.</summary>
    public struct Posture
    {
        public static readonly Posture Rest = new Posture { Stretch = Vector2.one };

        /// <summary>Width and height of the picture; 1 = as painted.</summary>
        public Vector2 Stretch;

        /// <summary>u on screen, right and up.</summary>
        public Vector2 Shift;

        /// <summary>Degrees that lift the head.</summary>
        public float Tilt;

        /// <summary>Call after the sprite got its own scale, which this multiplies.</summary>
        public void ApplyStretch(ISpriteView sprite, float scale)
        {
            // Pictures lie in the camera plane: x and z together are its width, y is its height.
            sprite.Root.localScale = new Vector3(Stretch.x, Stretch.y, Stretch.x) * scale;
        }

        public Vector2 MovePlane(Vector2 plane)
        {
            return plane + IsoView.PlaneRight * Shift.x;
        }

        public float MoveHeight(float height)
        {
            return height + Shift.y / IsoView.Squash;
        }
    }
}
