using System;
using System.Collections.Generic;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>Which parts of the belt can be flown to from the airlock through gaps wide enough to pass.</summary>
    internal sealed class ReachMap
    {
        private const double CellSize = 1;

        private readonly WalkGrid _grid;
        private readonly bool[] _reached;
        private readonly MapPoint _start;

        public ReachMap(MapOutline outline, List<SolidData> solids, double clearance, MapPoint start)
        {
            _start = start;
            _grid = new WalkGrid(outline.MinX, outline.MinZ, outline.MaxX, outline.MaxZ, CellSize, clearance);
            _grid.BlockOutside(outline);
            foreach (SolidData solid in solids)
            {
                _grid.Block(solid.Shape);
            }

            _reached = _grid.Flood(start.X, start.Z);
        }

        private ReachMap(ReachMap source, IEnumerable<SolidShape> extra)
        {
            _start = source._start;
            _grid = source._grid.Clone();
            foreach (SolidShape shape in extra)
            {
                _grid.Block(shape);
            }

            _reached = _grid.Flood(_start.X, _start.Z);
        }

        /// <summary>The same map with a few more things in the way.</summary>
        public ReachMap With(IEnumerable<SolidShape> extra)
        {
            return new ReachMap(this, extra);
        }

        /// <summary>True when a reached cell lies within the given distance.</summary>
        public bool CanReach(MapPoint point, double within = 1.5)
        {
            int rings = (int)Math.Ceiling(within);
            int column = _grid.ColumnOf(point.X);
            int row = _grid.RowOf(point.Z);
            for (int j = row - rings; j <= row + rings; j++)
            {
                for (int i = column - rings; i <= column + rings; i++)
                {
                    if (_grid.IsInside(i, j) && _reached[j * _grid.Columns + i])
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
