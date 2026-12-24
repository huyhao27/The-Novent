using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Content
{
    /// <summary>A design table: the first record names the columns, every other one is a row with a unique id.</summary>
    public static class CsvTable
    {
        private const char IdSeparator = '/';

        /// <param name="keyColumns">Columns that together identify a row; none = the first column.</param>
        public static List<TableRow> Parse(string name, string text, params string[] keyColumns)
        {
            var records = CsvReader.Read(name, text);
            if (records.Count == 0)
            {
                throw new FormatException($"Table '{name}' has no header.");
            }

            var header = records[0];
            var columns = new Dictionary<string, int>(header.Count);
            for (var i = 0; i < header.Count; i++)
            {
                var column = header[i].Trim();
                if (columns.ContainsKey(column))
                {
                    throw new FormatException($"Table '{name}' has column '{column}' twice.");
                }
                columns.Add(column, i);
            }

            var keys = keyColumns == null || keyColumns.Length == 0 ? new[] { header[0].Trim() } : keyColumns;
            foreach (var key in keys)
            {
                if (!columns.ContainsKey(key))
                {
                    throw new FormatException($"Table '{name}' has no column '{key}'.");
                }
            }

            var rows = new List<TableRow>(records.Count - 1);
            var ids = new HashSet<string>();
            for (var line = 1; line < records.Count; line++)
            {
                var cells = records[line];
                // A shifted row is almost always an unquoted comma; reading on would put numbers in the wrong fields.
                if (cells.Count != header.Count)
                {
                    throw new FormatException(
                        $"Table '{name}', record {line + 1} has {cells.Count} cells, the header has {header.Count}.");
                }

                var id = cells[columns[keys[0]]].Trim();
                for (var k = 1; k < keys.Length; k++)
                {
                    id += IdSeparator + cells[columns[keys[k]]].Trim();
                }
                if (id.Length == 0 || !ids.Add(id))
                {
                    throw new FormatException($"Table '{name}', record {line + 1}: id '{id}' is empty or repeated.");
                }
                rows.Add(new TableRow(name, id, columns, cells));
            }
            return rows;
        }
    }
}
