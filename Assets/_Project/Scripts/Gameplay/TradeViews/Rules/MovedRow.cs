using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>A lamp of a design table standing somewhere else.</summary>
    public sealed class MovedRow : ITableRow
    {
        private readonly ITableRow _row;
        private readonly Vector2 _place;

        public MovedRow(ITableRow row, Vector2 place)
        {
            _row = row;
            _place = place;
        }

        public string Id => _row.Id;

        public bool Has(string column) => _row.Has(column);

        public string Text(string column, string fallback = "") => _row.Text(column, fallback);

        public float Float(string column, float fallback = 0f)
        {
            return column == "X" ? _place.x : column == "Z" ? _place.y : _row.Float(column, fallback);
        }

        public int Int(string column, int fallback = 0) => _row.Int(column, fallback);

        public bool Bool(string column, bool fallback = false) => _row.Bool(column, fallback);

        public IReadOnlyList<string> List(string column) => _row.List(column);
    }
}
