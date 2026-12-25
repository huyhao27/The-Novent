using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>One loose bit of an effect as it is this frame; lengths in u on screen.</summary>
    public struct VfxBit
    {
        public Vector2 Place;

        /// <summary>The way it flies on screen, radians.</summary>
        public float Heading;

        /// <summary>0–1 of its life.</summary>
        public float Progress;

        public float Age;
        public float Size;

        /// <summary>From where it was born.</summary>
        public float Travelled;

        public Color Color;

        /// <summary>The last colour of its row.</summary>
        public Color EndColor;

        /// <summary>0–1, its own number.</summary>
        public float Share;
    }
}
