using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>
    /// Buckets of solids by square cell, so a query only looks at its neighbourhood. Built once: solids never move,
    /// and an open door stays in its cells and is skipped when asked.
    /// </summary>
    internal sealed class SolidGrid
    {
        private const double CellSize = 8;

        // Keeps a solid lying exactly on a cell line in both cells.
        private const double Margin = 0.01;

        private readonly MapSolid[] _solids;
        private readonly SolidShape[] _shapes;
        private readonly double _minX;
        private readonly double _minZ;
        private readonly int _columns;
        private readonly int _rows;
        private readonly int[] _cellStart;
        private readonly int[] _cellItems;

        public SolidGrid(IReadOnlyList<MapSolid> solids)
        {
            _solids = new MapSolid[solids.Count];
            _shapes = new SolidShape[solids.Count];
            double maxX = 0;
            double maxZ = 0;
            for (int i = 0; i < _solids.Length; i++)
            {
                _solids[i] = solids[i];
                SolidShape shape = SolidShape.Of(solids[i]);
                _shapes[i] = shape;
                bool isFirst = i == 0;
                _minX = isFirst ? shape.X - shape.ExtentX : Math.Min(_minX, shape.X - shape.ExtentX);
                _minZ = isFirst ? shape.Z - shape.ExtentZ : Math.Min(_minZ, shape.Z - shape.ExtentZ);
                maxX = isFirst ? shape.X + shape.ExtentX : Math.Max(maxX, shape.X + shape.ExtentX);
                maxZ = isFirst ? shape.Z + shape.ExtentZ : Math.Max(maxZ, shape.Z + shape.ExtentZ);
            }

            _minX -= Margin;
            _minZ -= Margin;
            _columns = _solids.Length == 0 ? 0 : (int)Math.Floor((maxX + Margin - _minX) / CellSize) + 1;
            _rows = _solids.Length == 0 ? 0 : (int)Math.Floor((maxZ + Margin - _minZ) / CellSize) + 1;
            _cellStart = new int[_columns * _rows + 1];
            _cellItems = Fill();
        }

        /// <summary>Deepest blocking solid a circle overlaps; the earlier solid wins a tie. False when it is free.</summary>
        public bool TryDeepest(double x, double z, double radius, out SolidContact deepest, out int index)
        {
            deepest = default;
            index = -1;
            int lastColumn = Math.Min(_columns - 1, ColumnOf(x + radius));
            int lastRow = Math.Min(_rows - 1, RowOf(z + radius));
            for (int row = Math.Max(0, RowOf(z - radius)); row <= lastRow; row++)
            {
                for (int column = Math.Max(0, ColumnOf(x - radius)); column <= lastColumn; column++)
                {
                    int cell = row * _columns + column;
                    for (int k = _cellStart[cell]; k < _cellStart[cell + 1]; k++)
                    {
                        int i = _cellItems[k];
                        if (!_solids[i].IsBlocking || !_shapes[i].TryContact(x, z, radius, out SolidContact contact))
                        {
                            continue;
                        }

                        if (index < 0 || contact.Depth > deepest.Depth || (contact.Depth == deepest.Depth && i < index))
                        {
                            deepest = contact;
                            index = i;
                        }
                    }
                }
            }

            return index >= 0;
        }

        /// <summary>True when something visible and blocking stands on the segment.</summary>
        public bool IsSightBlocked(double fromX, double fromZ, double toX, double toZ)
        {
            var walk = new CellWalk(this, fromX, fromZ, toX, toZ);
            while (walk.TryNext(out int cell, out _))
            {
                for (int k = _cellStart[cell]; k < _cellStart[cell + 1]; k++)
                {
                    int i = _cellItems[k];
                    MapSolid solid = _solids[i];
                    if (solid.IsBlocking && solid.Height > 0f && _shapes[i].CrossesSegment(fromX, fromZ, toX, toZ))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public double RayDistance(double x, double z, double directionX, double directionZ, double max)
        {
            double nearest = max;
            var walk = new CellWalk(this, x, z, x + directionX * max, z + directionZ * max);
            while (walk.TryNext(out int cell, out double enter))
            {
                if (enter * max > nearest)
                {
                    break;
                }

                for (int k = _cellStart[cell]; k < _cellStart[cell + 1]; k++)
                {
                    int i = _cellItems[k];
                    if (_solids[i].IsBlocking && _shapes[i].TryRay(x, z, directionX, directionZ, out double distance))
                    {
                        nearest = Math.Min(nearest, distance);
                    }
                }
            }

            return nearest;
        }

        public string IdOf(int index)
        {
            return _solids[index].Id;
        }

        private int[] Fill()
        {
            ForEachCell((cell, _) => _cellStart[cell + 1]++);
            for (int cell = 1; cell < _cellStart.Length; cell++)
            {
                _cellStart[cell] += _cellStart[cell - 1];
            }

            var items = new int[_cellStart[_cellStart.Length - 1]];
            var next = (int[])_cellStart.Clone();
            ForEachCell((cell, solid) => items[next[cell]++] = solid);
            return items;
        }

        private void ForEachCell(Action<int, int> visit)
        {
            for (int i = 0; i < _shapes.Length; i++)
            {
                SolidShape shape = _shapes[i];
                int lastColumn = Math.Min(_columns - 1, ColumnOf(shape.X + shape.ExtentX + Margin));
                int lastRow = Math.Min(_rows - 1, RowOf(shape.Z + shape.ExtentZ + Margin));
                for (int row = Math.Max(0, RowOf(shape.Z - shape.ExtentZ - Margin)); row <= lastRow; row++)
                {
                    for (int column = Math.Max(0, ColumnOf(shape.X - shape.ExtentX - Margin)); column <= lastColumn; column++)
                    {
                        visit(row * _columns + column, i);
                    }
                }
            }
        }

        private int ColumnOf(double x)
        {
            return (int)Math.Floor((x - _minX) / CellSize);
        }

        private int RowOf(double z)
        {
            return (int)Math.Floor((z - _minZ) / CellSize);
        }

        /// <summary>Visits the cells a segment passes, in order.</summary>
        private struct CellWalk
        {
            private readonly SolidGrid _grid;
            private readonly int _stepX;
            private readonly int _stepZ;
            private readonly double _deltaX;
            private readonly double _deltaZ;
            private int _column;
            private int _row;
            private double _nextX;
            private double _nextZ;
            private double _enter;

            public CellWalk(SolidGrid grid, double fromX, double fromZ, double toX, double toZ)
            {
                _grid = grid;
                _column = grid.ColumnOf(fromX);
                _row = grid.RowOf(fromZ);
                _enter = 0;
                Axis(fromX - grid._minX, toX - fromX, _column, out _stepX, out _deltaX, out _nextX);
                Axis(fromZ - grid._minZ, toZ - fromZ, _row, out _stepZ, out _deltaZ, out _nextZ);
            }

            /// <summary>Next cell inside the grid and how far along the segment (0..1) it starts.</summary>
            public bool TryNext(out int cell, out double enter)
            {
                while (_enter <= 1)
                {
                    bool isInside = _column >= 0 && _column < _grid._columns && _row >= 0 && _row < _grid._rows;
                    cell = _row * _grid._columns + _column;
                    enter = _enter;
                    if (_nextX < _nextZ)
                    {
                        _enter = _nextX;
                        _nextX += _deltaX;
                        _column += _stepX;
                    }
                    else
                    {
                        _enter = _nextZ;
                        _nextZ += _deltaZ;
                        _row += _stepZ;
                    }

                    if (isInside)
                    {
                        return true;
                    }
                }

                cell = -1;
                enter = 0;
                return false;
            }

            private static void Axis(double from, double along, int cell, out int step, out double delta, out double next)
            {
                step = along > 0 ? 1 : -1;
                if (Math.Abs(along) < 1e-12)
                {
                    delta = double.PositiveInfinity;
                    next = double.PositiveInfinity;
                    return;
                }

                delta = CellSize / Math.Abs(along);
                double edge = (along > 0 ? cell + 1 : cell) * CellSize;
                next = (edge - from) / along;
            }
        }
    }
}
