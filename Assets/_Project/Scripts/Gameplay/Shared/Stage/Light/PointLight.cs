using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>One lamp as it shines this frame.</summary>
    public struct PointLight
    {
        public Vector2 Position;
        public float Height;
        public float Radius;
        public Color Color;

        /// <summary>1 lights a white floor fully.</summary>
        public float Strength;

        /// <summary>Its light stays inside this room; null = it shines everywhere.</summary>
        public FloorOutline Room;

        /// <summary>A beam on the floor without a bulb to glow around.</summary>
        public bool IsFloorOnly;

        /// <summary>A spark in the air: a wide halo and no pool on the floor.</summary>
        public bool IsHanging;

        /// <summary>A flash lights the floor but never burns it out.</summary>
        public bool IsFlash;
    }
}
