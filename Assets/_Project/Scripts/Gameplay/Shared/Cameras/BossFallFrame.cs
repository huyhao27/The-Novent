using UnityEngine;

namespace Novent.Gameplay.Shared.Cameras
{
    /// <summary>The local picture of the falling boss during its camera shot.</summary>
    public readonly struct BossFallFrame
    {
        public BossFallFrame(Vector2 position, float tilt, bool hasLanded, bool isMirrored,
            Vector2 landing, bool isCameraApproaching, float motionRate)
        {
            Position = position;
            Tilt = tilt;
            HasLanded = hasLanded;
            IsMirrored = isMirrored;
            Landing = landing;
            IsCameraApproaching = isCameraApproaching;
            MotionRate = motionRate;
        }

        public Vector2 Position { get; }
        public float Tilt { get; }
        public bool HasLanded { get; }
        public bool IsMirrored { get; }
        public Vector2 Landing { get; }
        public bool IsCameraApproaching { get; }
        public float MotionRate { get; }
    }
}
