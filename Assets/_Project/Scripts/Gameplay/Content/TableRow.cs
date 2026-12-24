using System;
using System.Collections.Generic;
using System.Globalization;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Content
{
    public sealed class TableRow : ITableRow
    {
        private static readonly string[] s_empty = new string[0];

        private readonly IReadOnlyDictionary<string, int> _columns;
        private readonly IReadOnlyList<string> _cells;
        private readonly Dictionary<string, IReadOnlyList<string>> _lists = new();

        public TableRow(string table, string id, IReadOnlyDictionary<string, int> columns, IReadOnlyList<string> cells)
        {
            Table = table;
            Id = id;
            _columns = columns;
            _cells = cells;
        }

        public string Table { get; }

        public string Id { get; }

        public bool Has(string column)
        {
            return Cell(column).Length > 0;
        }

        public string Text(string column, string fallback = "")
        {
            var cell = Cell(column);
            return cell.Length > 0 ? cell : fallback;
        }

        public float Float(string column, float fallback = 0f)
        {
            var cell = Cell(column);
            if (cell.Length == 0)
            {
                return fallback;
            }
            if (float.TryParse(cell, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }
            throw Invalid(column, $"'{cell}' is not a number");
        }

        public int Int(string column, int fallback = 0)
        {
            var cell = Cell(column);
            if (cell.Length == 0)
            {
                return fallback;
            }
            if (int.TryParse(cell, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            {
                return value;
            }
            throw Invalid(column, $"'{cell}' is not a whole number");
        }

        public bool Bool(string column, bool fallback = false)
        {
            var cell = Cell(column);
            if (cell.Length == 0)
            {
                return fallback;
            }
            if (bool.TryParse(cell, out var value))
            {
                return value;
            }
            throw Invalid(column, $"'{cell}' is not true or false");
        }

        public IReadOnlyList<string> List(string column)
        {
            if (_lists.TryGetValue(column, out var list))
            {
                return list;
            }
            var cell = Cell(column);
            list = cell.Length == 0 ? s_empty : cell.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
            _lists.Add(column, list);
            return list;
        }

        /// <summary>An error that points the designer at the cell to fix.</summary>
        public InvalidOperationException Invalid(string column, string problem)
        {
            return new InvalidOperationException($"Table '{Table}', row '{Id}', column '{column}': {problem}.");
        }

        private string Cell(string column)
        {
            return _columns.TryGetValue(column, out var index) ? _cells[index].Trim() : string.Empty;
        }
    }
}
