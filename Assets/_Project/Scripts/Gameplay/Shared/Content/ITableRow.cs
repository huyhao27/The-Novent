using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Content
{
    /// <summary>One row of a design table. Blank cells read as the fallback.</summary>
    public interface ITableRow
    {
        string Id { get; }

        bool Has(string column);

        string Text(string column, string fallback = "");

        float Float(string column, float fallback = 0f);

        int Int(string column, int fallback = 0);

        bool Bool(string column, bool fallback = false);

        /// <summary>Cells holding several values separated by '|'.</summary>
        IReadOnlyList<string> List(string column);
    }
}
