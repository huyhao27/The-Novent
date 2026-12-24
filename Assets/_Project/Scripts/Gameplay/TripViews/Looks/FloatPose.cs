namespace Novent.Gameplay.TripViews
{
    /// <summary>How far floating moves a thing from its place this moment.</summary>
    public readonly struct FloatPose
    {
        public FloatPose(float height, float tilt)
        {
            Height = height;
            Tilt = tilt;
        }

        /// <summary>u up or down.</summary>
        public float Height { get; }

        /// <summary>Degrees counter-clockwise on screen.</summary>
        public float Tilt { get; }
    }
}
