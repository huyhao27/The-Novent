using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Rows of tables whose numbers only this module reads.</summary>
    public static class ContentRows
    {
        public static ITableRow RequireRow(this IContentDatabase content, string table, string id)
        {
            foreach (var row in content.Rows(table))
            {
                if (row.Id == id)
                {
                    return row;
                }
            }
            throw new KeyNotFoundException($"Table '{table}' has no row '{id}'.");
        }
    }
}
