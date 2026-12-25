namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Where a background layer lies.</summary>
    public readonly struct PaintedDepth
    {
        public PaintedDepth(float parallax, float pushBack)
        {
            Parallax = parallax;
            PushBack = pushBack;
        }

        /// <summary>Share of the camera's way that the layer moves on screen; 1 = the map.</summary>
        public float Parallax { get; }

        /// <summary>u behind the play plane.</summary>
        public float PushBack { get; }
    }
}
