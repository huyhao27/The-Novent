using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>What the belt's map file says about the background layers, the current round the belt and shadows.</summary>
    public sealed class LayerTable
    {
        private const string MooringArea = "ember_mooring";
        private const string AreaPrefix = "outer_belt_";
        private const float Percent = 0.01f;
        private const string FloatLayer = "L2";
        private const float DefaultFloatCell = 8f;
        private static readonly float[] s_defaultFloatChance = { 0.65f, 0.85f, 1f };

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
                        MaxDriftSpeed = Number(row, "MaxDriftSpeed"),
                        FloatCell = FloatCell(row),
                        FloatChance = row["FloatChance"] is JArray chances ? chances.ToObject<float[]>() : s_defaultFloatChance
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

            Streaks = ReadStreaks(root["MapBounds"]["OpenRim"]);
            Shadow = ReadShadow(root["ShadowVisualProfile"][0]);
        }

        public StreakNumbers Streaks { get; }

        public DropShadowNumbers Shadow { get; }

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

        private static StreakNumbers ReadStreaks(JToken rim)
        {
            const float CountedArea = 100f;
            var row = rim["FlowStreak"];
            return new StreakNumbers
            {
                From = Number(row, "FromDistance"),
                To = Number(row, "ToDistance"),
                CellSize = Mathf.Sqrt(CountedArea / Number(row, "CountPer100SquareU")),
                MinLength = (float)row["Length"][0],
                MaxLength = (float)row["Length"][1],
                MaxWidth = Number(row, "MaxWidth"),
                MinSpeed = (float)row["Speed"][0],
                MaxSpeed = (float)row["Speed"][1],
                CalmWidth = Number(rim, "CalmWidth"),
                PushSpeed = Number(rim, "PushSpeed")
            };
        }

        private static DropShadowNumbers ReadShadow(JToken row)
        {
            var offset = row["OffsetDirection"];
            return new DropShadowNumbers
            {
                MaxDepth = Number(row, "MaxReceiverDistance"),
                SizeFloor = Number(row, "SizeFloor"),
                SizeDivisor = Number(row, "SizeDistanceDivisor"),
                AlphaFloor = Number(row, "OpacityFloor"),
                AlphaBase = Number(row, "OpacityBase"),
                AlphaDivisor = Number(row, "OpacityDistanceDivisor"),
                BlurBase = Number(row, "BlurBase"),
                BlurPerUnit = Number(row, "BlurPerUnit"),
                ShipLookDistance = Number(row, "ShipLookDistance"),
                HeightGain = Number(row, "HeightGain"),
                Strength = Number(row, "StrengthMultiplier"),
                BlendSeconds = Number(row, "ReceiverTransition"),
                OffsetPerDepth = new Vector2((float)offset[0], (float)offset[1]) * Number(row, "OffsetPerHeight")
            };
        }

        private static IEnumerable<JToken> Rows(JToken parent, string name)
        {
            return parent?[name] as JArray ?? throw new InvalidOperationException($"Map file: '{name}' is missing.");
        }

        private static float FloatCell(JToken row)
        {
            return row["FloatCell"] != null ? Number(row, "FloatCell")
                : (string)row["LayerID"] == FloatLayer ? DefaultFloatCell
                : 0f;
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
