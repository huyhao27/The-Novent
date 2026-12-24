namespace Novent.Gameplay.Shared.Map
{
    /// <summary>How deep a circle sits in a solid and the way out of it.</summary>
    public readonly struct SolidContact
    {
        public SolidContact(double depth, double normalX, double normalZ)
        {
            Depth = depth;
            NormalX = normalX;
            NormalZ = normalZ;
            HasCorner = false;
            CornerX = 0;
            CornerZ = 0;
        }

        public SolidContact(double depth, double normalX, double normalZ, double cornerX, double cornerZ)
        {
            Depth = depth;
            NormalX = normalX;
            NormalZ = normalZ;
            HasCorner = true;
            CornerX = cornerX;
            CornerZ = cornerZ;
        }

        public double Depth { get; }

        public double NormalX { get; }

        public double NormalZ { get; }

        /// <summary>True when only a box corner is touched; small overlaps there may be rounded off.</summary>
        public bool HasCorner { get; }

        public double CornerX { get; }

        public double CornerZ { get; }
    }
}
