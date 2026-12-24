using UnityEngine;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>
    /// A point as the map files write it. Generation stays in double precision until the scene is built, so every
    /// machine takes the same decisions from the same seed.
    /// </summary>
    internal readonly struct MapPoint
    {
        public MapPoint(double x, double z)
        {
            X = x;
            Z = z;
        }

        public double X { get; }

        public double Z { get; }

        public Vector2 ToVector()
        {
            return new Vector2((float)X, (float)Z);
        }

        public double DistanceTo(MapPoint other)
        {
            double dx = X - other.X;
            double dz = Z - other.Z;
            return System.Math.Sqrt(dx * dx + dz * dz);
        }
    }
}
