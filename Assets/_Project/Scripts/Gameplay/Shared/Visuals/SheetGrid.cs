using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>
    /// How a sheet of equal cells is cut. Cells are parts of the whole picture, not pixels, so a sheet
    /// imported smaller than it was drawn still fits.
    /// </summary>
    public readonly struct SheetGrid
    {
        /// <param name="cellSize">Size of one cell on screen, u.</param>
        /// <param name="pivot">Foot point in a cell, 0-1 from its lower left corner.</param>
        public SheetGrid(int columns, int rows, Vector2 cellSize, Vector2 pivot)
        {
            Columns = columns;
            Rows = rows;
            CellSize = cellSize;
            Pivot = pivot;
        }

        public int Columns { get; }

        public int Rows { get; }

        public Vector2 CellSize { get; }

        public Vector2 Pivot { get; }

        /// <param name="row">Counted from the top of the picture.</param>
        public Rect AreaOf(Rect sheet, int column, int row)
        {
            var width = sheet.width / Columns;
            var height = sheet.height / Rows;
            return new Rect(sheet.x + column * width, sheet.yMax - (row + 1) * height, width, height);
        }
    }
}
