using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The light an effect throws on its surroundings this frame.</summary>
    public struct VfxLight
    {
        public Vector3 Position;
        public float Radius;
        public Color Color;
        public float Strength;
    }
}
