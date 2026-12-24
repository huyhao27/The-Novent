using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Map
{
    /// <summary>
    /// The space cut into square cells, each open or blocked for the centre of a body that needs some clearance.
    /// Base of the map generator's reachability checks and of GridPathfinder.
    /// </summary>
    public sealed class WalkGrid
    {
        private readonly bool[] _blocked;

        public WalkGrid(double minX, double minZ, double maxX, double maxZ, double cellSize, double clearance)
        {
            MinX = minX;
            MinZ = minZ;
            CellSize = cellSize;
            Clearance = clearance;
            Columns = (int)Math.Floor((maxX - minX) / cellSize + 0.5);
            Rows = (int)Math.Floor((maxZ - minZ) / cellSize + 0.5);
            _blocked = new bool[Columns * Rows];
        }

        private WalkGrid(WalkGrid source)
        {
            MinX = source.MinX;
            MinZ = source.MinZ;
            CellSize = source.CellSize;
            Clearance = source.Clearance;
            Columns = source.Columns;
            Rows = source.Rows;
            _blocked = (bool[])source._blocked.Clone();
        }

        public double MinX { get; }

        public double MinZ { get; }

        public double CellSize { get; }

        /// <summary>Distance a cell centre must keep from every solid.</summary>
        public double Clearance { get; }

        public int Columns { get; }

        public int Rows { get; }

        public int Count => _blocked.Length;

        public WalkGrid Clone()
        {
            return new WalkGrid(this);
        }

        public int ColumnOf(double x)
        {
            return (int)Math.Floor((x - MinX) / CellSize);
        }

        public int RowOf(double z)
        {
            return (int)Math.Floor((z - MinZ) / CellSize);
        }

        public double CenterX(int column)
        {
            return MinX + (column + 0.5) * CellSize;
        }

        public double CenterZ(int row)
        {
            return MinZ + (row + 0.5) * CellSize;
        }

        public bool IsInside(int column, int row)
        {
            return column >= 0 && column < Columns && row >= 0 && row < Rows;
        }

        public bool IsBlocked(int cell)
        {
            return _blocked[cell];
        }

        public bool IsOpen(int column, int row)
        {
            return IsInside(column, row) && !_blocked[row * Columns + column];
        }

        public void Block(in SolidShape shape)
        {
            double reach = shape.OuterRadius + Clearance;
            int lastColumn = Math.Min(Columns - 1, ColumnOf(shape.X + reach));
            int lastRow = Math.Min(Rows - 1, RowOf(shape.Z + reach));
            for (int row = Math.Max(0, RowOf(shape.Z - reach)); row <= lastRow; row++)
            {
                for (int column = Math.Max(0, ColumnOf(shape.X - reach)); column <= lastColumn; column++)
                {
                    int cell = row * Columns + column;
                    if (!_blocked[cell] && shape.DistanceTo(CenterX(column), CenterZ(row)) < Clearance)
                    {
                        _blocked[cell] = true;
                    }
                }
            }
        }

        /// <summary>Blocks every cell whose centre lies outside the outline.</summary>
        public void BlockOutside(MapOutline outline)
        {
            var crossings = new List<double>();
            for (int row = 0; row < Rows; row++)
            {
                crossings.Clear();
                outline.CollectCrossings(CenterZ(row), crossings);
                crossings.Sort();
                int column = 0;
                for (int i = 0; i + 1 < crossings.Count; i += 2)
                {
                    int first = Math.Max(0, (int)Math.Ceiling((crossings[i] - MinX) / CellSize - 0.5));
                    for (; column < first && column < Columns; column++)
                    {
                        _blocked[row * Columns + column] = true;
                    }

                    while (column < Columns && CenterX(column) <= crossings[i + 1])
                    {
                        column++;
                    }
                }

                for (; column < Columns; column++)
                {
                    _blocked[row * Columns + column] = true;
                }
            }
        }

        /// <summary>Marks every cell reachable from a point in four directions. The start cell always counts.</summary>
        public bool[] Flood(double x, double z)
        {
            var seen = new bool[_blocked.Length];
            var open = new Stack<int>();
            int start = RowOf(z) * Columns + ColumnOf(x);
            seen[start] = true;
            open.Push(start);
            while (open.Count > 0)
            {
                int cell = open.Pop();
                int column = cell % Columns;
                Visit(cell - 1, column > 0, seen, open);
                Visit(cell + 1, column < Columns - 1, seen, open);
                Visit(cell - Columns, cell >= Columns, seen, open);
                Visit(cell + Columns, cell < _blocked.Length - Columns, seen, open);
            }

            return seen;
        }

        private void Visit(int cell, bool exists, bool[] seen, Stack<int> open)
        {
            if (exists && !seen[cell] && !_blocked[cell])
            {
                seen[cell] = true;
                open.Push(cell);
            }
        }
    }
}
