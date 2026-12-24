using UnityEngine;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>An axis-aligned rectangle of a map file (Min, Max).</summary>
    internal readonly struct MapArea
    {
        public MapArea(MapPoint min, MapPoint max)
        {
            Min = min;
            Max = max;
        }

        public MapPoint Min { get; }

        public MapPoint Max { get; }

        public double CenterX => (Min.X + Max.X) / 2;

        public double CenterZ => (Min.Z + Max.Z) / 2;

        public double Width => Max.X - Min.X;

        public double Depth => Max.Z - Min.Z;

        public Rect ToRect()
        {
            return Rect.MinMaxRect((float)Min.X, (float)Min.Z, (float)Max.X, (float)Max.Z);
        }
    }
}
