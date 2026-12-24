using System.Collections.Generic;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>The solids standing so far and the questions the generator asks about them.</summary>
    internal sealed class ObstacleField
    {
        private readonly int _fixedCount;

        public ObstacleField(IEnumerable<SolidData> fixtures)
        {
            All = new List<SolidData>(fixtures);
            _fixedCount = All.Count;
        }

        public List<SolidData> All { get; }

        public void Add(SolidData solid)
        {
            All.Add(solid);
        }

        public List<SolidData> Added()
        {
            return All.GetRange(_fixedCount, All.Count - _fixedCount);
        }

        /// <summary>
        /// True when the solid leaves no slit next to a neighbour: it keeps the gap, or merges with a wreck that is
        /// not a landmark.
        /// </summary>
        public bool FitsBeside(SolidData solid, double minGap)
        {
            foreach (SolidData other in All)
            {
                double reach = other.OuterRadius + solid.OuterRadius + minGap;
                if (!IsNear(other, solid.Shape.X, solid.Shape.Z, reach))
                {
                    continue;
                }

                double gap = solid.Shape.GapTo(other.Shape);
                if (gap < minGap && (gap > 0 || other.IsFixture))
                {
                    return false;
                }
            }

            return true;
        }

        public bool IsClear(MapPoint point, double radius)
        {
            foreach (SolidData other in All)
            {
                if (IsNear(other, point.X, point.Z, other.OuterRadius + radius)
                    && other.Shape.DistanceTo(point.X, point.Z) < radius)
                {
                    return false;
                }
            }

            return true;
        }

        public bool Overlaps(in SolidShape shape)
        {
            double radius = shape.OuterRadius;
            foreach (SolidData other in All)
            {
                if (IsNear(other, shape.X, shape.Z, other.OuterRadius + radius) && shape.GapTo(other.Shape) <= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNear(SolidData solid, double x, double z, double reach)
        {
            double dx = solid.Shape.X - x;
            double dz = solid.Shape.Z - z;
            return dx * dx + dz * dz < reach * reach;
        }
    }
}
