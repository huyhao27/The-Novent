using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How one thing looks this frame.</summary>
    public struct Marker
    {
        public string ArtId;
        public string State;
        public Vector2 Position;
        public float Height;
        public float Scale;
        public float Tilt;
        public bool IsFlipped;
        public Color Tint;

        /// <summary>Ground ring that tells what kind of thing it is; radius 0 = none.</summary>
        public Color RingColor;
        public float RingRadius;

        /// <summary>Size of the gray box while there is no art.</summary>
        public Vector2 BoxSize;
        public float BoxHeight;

        public static Marker Of(string artId, string state, Vector2 position)
        {
            return new Marker
            {
                ArtId = artId, State = state, Position = position, Scale = 1f, Tint = Color.white,
                BoxSize = new Vector2(0.6f, 0.6f), BoxHeight = 0.6f
            };
        }
    }
}
