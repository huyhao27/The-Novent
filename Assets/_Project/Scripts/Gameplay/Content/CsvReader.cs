using System;
using System.Collections.Generic;
using System.Text;

namespace Novent.Gameplay.Content
{
    /// <summary>Splits csv text into records of cells. Quoted cells may hold commas, quotes and line breaks.</summary>
    public static class CsvReader
    {
        public static List<List<string>> Read(string name, string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var records = new List<List<string>>();
            var record = new List<string>();
            var cell = new StringBuilder();
            var isQuoted = false;
            // Excel saves UTF-8 with a byte order mark, which would become part of the first column name.
            var start = text.Length > 0 && text[0] == '\uFEFF' ? 1 : 0;

            for (var i = start; i < text.Length; i++)
            {
                var c = text[i];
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
                }
                else if (c == '"' && cell.Length == 0)
                {
                    isQuoted = true;
                }
                else if (c == ',')
                {
                    record.Add(cell.ToString());
                    cell.Clear();
                }
                else if (c == '\n')
                {
                    Close(records, ref record, cell);
                }
                else if (c != '\r')
                {
                    cell.Append(c);
                }
            }

            if (isQuoted)
            {
                throw new FormatException($"'{name}': a quoted cell is never closed.");
            }
            Close(records, ref record, cell);
            return records;
        }

        private static void Close(List<List<string>> records, ref List<string> record, StringBuilder cell)
        {
            record.Add(cell.ToString());
            cell.Clear();
            if (record.Count > 1 || record[0].Length > 0)
            {
                records.Add(record);
            }
            record = new List<string>();
        }
    }
}
