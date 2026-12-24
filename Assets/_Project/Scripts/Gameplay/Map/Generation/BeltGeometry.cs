using System;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Generation
{
    internal static class BeltGeometry
    {
        /// <summary>A strip of some width along a segment, square at both ends.</summary>
        public static SolidShape Strip(MapPoint from, MapPoint to, double width)
        {
            double dx = to.X - from.X;
            double dz = to.Z - from.Z;
            double length = Math.Sqrt(dx * dx + dz * dz);
            return SolidShape.Box(
                (from.X + to.X) / 2, (from.Z + to.Z) / 2, length > 0 ? length : 0.01, width, Math.Atan2(dz, dx) * 180 / Math.PI);
        }

        public static SolidShape Strip(HazardData hazard, SpawnSettings spawns)
        {
            return Strip(hazard.Start, hazard.End, spawns.HazardShapes[hazard.ProfileId].Width);
        }

        public static SolidShape Circle(MapPoint center, double radius)
        {
            return SolidShape.Circle(center.X, center.Z, radius);
        }

        public static SolidShape Box(MapArea area)
        {
            return SolidShape.Box(area.CenterX, area.CenterZ, area.Width, area.Depth, 0);
        }
    }
}
