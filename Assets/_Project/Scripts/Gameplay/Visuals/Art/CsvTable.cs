using System;
using System.Collections.Generic;
using System.Text;

namespace Novent.Gameplay.Visuals.Art
{
    /// <summary>Minimal CSV reader for the art tables: quoted cells, doubled quotes, header row.</summary>
    public sealed class CsvTable
    {
        private readonly Dictionary<string, int> _columns = new(StringComparer.Ordinal);
        private readonly List<List<string>> _rows = new();

        private CsvTable()
        {
        }

        public int Count => _rows.Count;

        public static CsvTable Parse(string text)
        {
            var table = new CsvTable();
            var cells = new List<string>();
            var cell = new StringBuilder();
            var isQuoted = false;
            var hasHeader = false;
            for (var i = 0; i <= text.Length; i++)
            {
                var c = i < text.Length ? text[i] : '\n';
                if (isQuoted)
                {
                    if (c != '"')
                    {
                        cell.Append(c);
                    }
                    else if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        cell.Append('"');
                        i++;
                    }
                    else
                    {
                        isQuoted = false;
                    }
                    continue;
                }
                switch (c)
                {
                    case '"':
                        isQuoted = true;
                        break;
                    case ',':
                        cells.Add(cell.ToString());
                        cell.Clear();
                        break;
                    case '\r':
                    case '\uFEFF':
                        break;
                    case '\n':
                        cells.Add(cell.ToString());
                        cell.Clear();
                        if (cells.Count > 1 || cells[0].Length > 0)
                        {
                            if (hasHeader)
                            {
                                table._rows.Add(new List<string>(cells));
                            }
                            else
                            {
                                for (var column = 0; column < cells.Count; column++)
                                {
                                    table._columns[cells[column]] = column;
                                }
                                hasHeader = true;
                            }
                        }
                        cells.Clear();
                        break;
                    default:
                        cell.Append(c);
                        break;
                }
            }
            return table;
        }

        /// <summary>Empty string for a missing column or a short row.</summary>
        public string Get(int row, string column)
        {
            return _columns.TryGetValue(column, out var index) && index < _rows[row].Count
                ? _rows[row][index]
                : string.Empty;
        }
    }
}
