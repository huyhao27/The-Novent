using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>A picture of the background as it lies on screen this frame.</summary>
    public struct DeepShape
    {
        public Mesh Mesh;
        public Texture Texture;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
        public PaintedLayer Layer;
    }
}
