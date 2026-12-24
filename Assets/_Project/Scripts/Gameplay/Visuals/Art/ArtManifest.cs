using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Novent.Gameplay.Visuals.Art
{
    /// <summary>Reads AssetManifest.csv. Its columns are the contract with the artist.</summary>
    public static class ArtManifest
    {
        private const string PackRoot = "Art/";

        public static List<ArtRow> Parse(string csv)
        {
            var table = CsvTable.Parse(csv);
            var rows = new List<ArtRow>(table.Count);
            for (var i = 0; i < table.Count; i++)
            {
                var file = table.Get(i, "File");
                if (file.Length == 0)
                {
                    continue;
                }
                if (file.StartsWith(PackRoot, StringComparison.Ordinal))
                {
                    file = file.Substring(PackRoot.Length);
                }
                if (!Enum.TryParse(table.Get(i, "Kind"), true, out ArtKind kind))
                {
                    kind = ArtKind.Image;
                }
                var row = new ArtRow(file, kind, (int)Number(table.Get(i, "Width")), (int)Number(table.Get(i, "Height")))
                {
                    PixelsPerUnit = Number(table.Get(i, "PixelsPerUnit")),
                    WorldHeight = Number(table.Get(i, "WorldHeight")),
                    Footprint = ParseFootprint(table.Get(i, "Footprint"))
                };
                var pivotX = table.Get(i, "PivotX");
                var pivotY = table.Get(i, "PivotY");
                if (pivotX.Length > 0 && pivotY.Length > 0)
                {
                    row.HasPivot = true;
                    row.Pivot = new Vector2(Number(pivotX), Number(pivotY));
                }
                var position = Numbers(table.Get(i, "RoomPosition"));
                if (position.Count >= 2)
                {
                    row.HasRoomPosition = true;
                    row.RoomPosition = new Vector2(position[0], position[1]);
                }
                rows.Add(row);
            }
            return rows;
        }

        /// <summary>
        /// Accepts {"r": n}, {"w": n, "d": n} or a polygon [[x, z], …] and returns width and depth.
        /// </summary>
        public static Vector2 ParseFootprint(string text)
        {
            var values = Numbers(text);
            if (values.Count == 0)
            {
                return Vector2.zero;
            }
            if (text.IndexOf("\"r\"", StringComparison.Ordinal) >= 0)
            {
                return new Vector2(values[0] * 2f, values[0] * 2f);
            }
            if (text.IndexOf("\"w\"", StringComparison.Ordinal) >= 0)
            {
                return values.Count >= 2 ? new Vector2(values[0], values[1]) : Vector2.zero;
            }
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i + 1 < values.Count; i += 2)
            {
                var point = new Vector2(values[i], values[i + 1]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return values.Count >= 2 ? max - min : Vector2.zero;
        }

        private static float Number(string text)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0f;
        }

        private static List<float> Numbers(string text)
        {
            var values = new List<float>();
            var start = -1;
            for (var i = 0; i <= text.Length; i++)
            {
                var isDigit = i < text.Length && (char.IsDigit(text[i]) || text[i] == '.' || text[i] == '-');
                if (isDigit && start < 0)
                {
                    start = i;
                }
                else if (!isDigit && start >= 0)
                {
                    values.Add(Number(text.Substring(start, i - start)));
                    start = -1;
                }
            }
            return values;
        }
    }
}
