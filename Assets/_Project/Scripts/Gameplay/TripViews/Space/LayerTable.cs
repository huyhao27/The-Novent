using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Novent.Gameplay.TripViews
{
    /// <summary>LayerVisualProfile, LayerCoverage and DepthColumns of the belt's map file.</summary>
    public sealed class LayerTable
    {
        private const string MooringArea = "ember_mooring";
        private const string AreaPrefix = "outer_belt_";
        private const float Percent = 0.01f;

        private readonly Dictionary<string, LayerNumbers> _layers = new();
        private readonly Dictionary<string, JToken> _coverage = new();
        private readonly List<(string Area, float MaxX)> _columns = new();

        public LayerTable(string json)
        {
            var root = JObject.Parse(json);
            foreach (var row in Rows(root, "LayerVisualProfile"))
            {
                if (row["HeightRange"] is JArray heights)
                {
                    _layers[(string)row["LayerID"]] = new LayerNumbers
                    {
                        MinHeight = (float)heights[0],
                        MaxHeight = (float)heights[1],
                        Parallax = (float)row["Parallax"],
                        Brightness = Number(row, "BrightnessCap") * Percent,
                        Saturation = Number(row, "Saturation") * Percent,
                        MaxDriftSpeed = Number(row, "MaxDriftSpeed")
                    };
                }
            }

            foreach (var row in Rows(root, "LayerCoverage"))
            {
                _coverage[(string)row["Area"]] = row;
            }

            foreach (var row in Rows(root["MapBounds"], "DepthColumns"))
            {
                _columns.Add((AreaPrefix + ((string)row["DepthTag"]).ToLowerInvariant(), (float)row["MaxX"]));
            }
        }

        public LayerNumbers Of(string layerId)
        {
            return _layers.TryGetValue(layerId, out var numbers)
                ? numbers
                : throw new InvalidOperationException($"Map file: LayerVisualProfile has no layer '{layerId}'.");
        }

        /// <summary>Share of the picture this layer covers in each area; empty when the map does not say.</summary>
        public LayerCoverage CoverageOf(string layerId)
        {
            var column = layerId + "CoveragePercent";
            var areas = new List<(float, float)>();
            foreach (var (area, maxX) in _columns)
            {
                areas.Add((maxX, Coverage(area, column)));
            }

            return new LayerCoverage(areas, Coverage(MooringArea, column));
        }

        private static IEnumerable<JToken> Rows(JToken parent, string name)
        {
            return parent?[name] as JArray ?? throw new InvalidOperationException($"Map file: '{name}' is missing.");
        }

        private static float Number(JToken row, string name)
        {
            var value = row[name];
            return value == null || value.Type == JTokenType.Null ? 0f : (float)value;
        }

        private float Coverage(string area, string column)
        {
            return _coverage.TryGetValue(area, out var row) ? Number(row, column) * Percent : 0f;
        }
    }
}
