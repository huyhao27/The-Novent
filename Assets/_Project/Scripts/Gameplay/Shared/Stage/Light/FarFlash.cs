using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>A flash behind one layer of the background and all nearer ones, as it shines this frame.</summary>
    public struct FarFlash
    {
        /// <summary>The furthest layer that is not in front of it.</summary>
        public string LayerId;

        public Vector2 Position;
        public float Radius;
        public Color Color;

        /// <summary>0–1.</summary>
        public float Strength;
    }
}
