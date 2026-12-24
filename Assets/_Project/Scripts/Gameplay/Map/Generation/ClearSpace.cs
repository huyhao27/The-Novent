using System.Collections.Generic;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>Where no obstacle may stand: around the airlock and Cinder, in pockets and along the routes.</summary>
    internal sealed class ClearSpace
    {
        // Half widths of the lanes kept open along the drawn routes, u.
        private const double MainRouteHalfWidth = 2.75;
        private const double SideRouteHalfWidth = 2;
        private const double AirlockRadius = 20;
        private const double MouthMargin = 3;
        private const double FixedNodeRadius = 2;

        private readonly BeltData _belt;
        private readonly List<SolidShape> _shapes = new();
        private readonly List<double> _outerRadii = new();

        public ClearSpace(BeltData belt)
        {
            _belt = belt;
            Airlock = BeltGeometry.Circle(belt.PlayerStart, AirlockRadius);
            Cinder = BeltGeometry.Box(belt.CinderClearing);
            Add(Airlock);
            Add(Cinder);
            foreach (PocketData pocket in belt.Pockets)
            {
                foreach (PocketOpening mouth in pocket.Mouths)
                {
                    Add(BeltGeometry.Circle(mouth.Center, mouth.Radius + MouthMargin));
                }

                foreach (PocketOpening room in pocket.Rooms)
                {
                    Add(BeltGeometry.Circle(room.Center, room.Radius));
                }
            }

            foreach (PlacedPoint node in belt.Example.Nodes)
            {
                if (node.Scope != null)
                {
                    Add(BeltGeometry.Circle(node.Position, FixedNodeRadius));
                }
            }

            AddRoutes(belt.MainRoutes, MainRouteHalfWidth);
            AddRoutes(belt.SideRoutes, SideRouteHalfWidth);
        }

        public SolidShape Airlock { get; }

        public SolidShape Cinder { get; }

        public bool Allows(SolidData solid)
        {
            double x = solid.Shape.X;
            double z = solid.Shape.Z;
            if (!_belt.Outline.Contains(x, z) || _belt.IsInHole(x, z) || _belt.KeelInterior.Contains(x, z))
            {
                return false;
            }

            for (int i = 0; i < _shapes.Count; i++)
            {
                double dx = _shapes[i].X - x;
                double dz = _shapes[i].Z - z;
                double reach = _outerRadii[i] + solid.OuterRadius;
                if (dx * dx + dz * dz < reach * reach && solid.Shape.GapTo(_shapes[i]) <= 0)
                {
                    return false;
                }
            }

            return true;
        }

        private void AddRoutes(List<List<MapPoint>> routes, double halfWidth)
        {
            foreach (List<MapPoint> route in routes)
            {
                for (int i = 1; i < route.Count; i++)
                {
                    Add(BeltGeometry.Strip(route[i - 1], route[i], halfWidth * 2));
                }
            }
        }

        private void Add(in SolidShape shape)
        {
            _shapes.Add(shape);
            _outerRadii.Add(shape.OuterRadius);
        }
    }
}
