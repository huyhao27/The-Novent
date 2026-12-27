using System;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// A space cut into 1 u cells, each open or not for the centre of one body size. A cell is measured the first
    /// time somebody asks and remembered until Forget, so nobody pays for the parts of the map no search reaches.
    /// </summary>
    public sealed class PathGrid
    {
        private readonly OpenWater _water;
        private readonly Vector2 _origin;
        private readonly CellState[] _cells;

        public PathGrid(OpenWater water, Rect bounds, float clearance)
        {
            _water = water;
            Clearance = clearance;
            _origin = new Vector2(Mathf.Floor(bounds.xMin), Mathf.Floor(bounds.yMin));
            Columns = Mathf.CeilToInt(bounds.xMax - _origin.x);
            Rows = Mathf.CeilToInt(bounds.yMax - _origin.y);
            _cells = new CellState[Columns * Rows];
        }

        private enum CellState : byte
        {
            Unknown = 0,
            Open = 1,
            Blocked = 2
        }

        /// <summary>Radius that must fit around a cell's centre.</summary>
        public float Clearance { get; }

        public int Columns { get; }

        public int Rows { get; }

        public int Count => _cells.Length;

        public int ColumnOf(float x)
        {
            return Mathf.FloorToInt(x - _origin.x);
        }

        public int RowOf(float z)
        {
            return Mathf.FloorToInt(z - _origin.y);
        }

        public bool Contains(int column, int row)
        {
            return column >= 0 && column < Columns && row >= 0 && row < Rows;
        }

        public Vector2 CenterOf(int cell)
        {
            return _origin + new Vector2(cell % Columns + 0.5f, cell / Columns + 0.5f);
        }

        public bool IsOpen(int column, int row)
        {
            if (!Contains(column, row))
            {
                return false;
            }
            var cell = row * Columns + column;
            if (_cells[cell] == CellState.Unknown)
            {
                _cells[cell] = _water.Fits(CenterOf(cell), Clearance) ? CellState.Open : CellState.Blocked;
            }
            return _cells[cell] == CellState.Open;
        }

        /// <summary>Something opened, closed or broke: measure again.</summary>
        public void Forget()
        {
            Array.Clear(_cells, 0, _cells.Length);
        }
    }
}
