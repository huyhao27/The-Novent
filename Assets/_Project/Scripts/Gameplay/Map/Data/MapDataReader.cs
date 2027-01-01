using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>Reads the three map files. Where a design table holds the same number, the table wins.</summary>
    internal static class MapDataReader
    {
        public const string MapFile = "BeltAndCinder";
        public const string ShapeFile = "BeltShape";
        public const string NamesFile = "BeltNames";
        public const string RegionFile = "BeltRegions";

        public static MapData Read(IContentFiles files, IContentDatabase content)
        {
            JObject mapFile = JObject.Parse(files.Map(MapFile));
            FillBlanks(mapFile);
            var map = new JsonNode(mapFile, MapFile);
            var shape = new JsonNode(JObject.Parse(files.Map(ShapeFile)), ShapeFile);
            var names = new MapNames(new JsonNode(JArray.Parse(files.Map(NamesFile)), NamesFile));
            return new MapData
            {
                Belt = new BeltDataReader(map, shape, names, content).Read(),
                Cinder = CinderDataReader.Read(map),
                BeaconDiscoveryRadius = map["ExtractionProfile"].Items()[0]["RecallDiscoveryRadius"].Number(),
                PickupRadius = map["InventoryRules"].Items()[0]["PickupInteractionRadius"].Number(),
                RevealRadius = map["NavigationProfile"].Items()[0]["RevealRadius"].Number(),
                Regions = ReadRegions(new JsonNode(JObject.Parse(files.Map(RegionFile)), RegionFile))
            };
        }

        // The regions of the painted map; each is named like the area label it belongs to.
        private static List<Shared.Map.MapRegion> ReadRegions(JsonNode file)
        {
            return file["vung"].Map(region => new Shared.Map.MapRegion(
                "AREA:" + region["ten"].Text(),
                region["vong_u"].Map(ring => new Shared.Map.MapOutline(
                    ring.Map(point => point.Point().ToVector()).ToArray()))));
        }

        /// <summary>A solid written with Shape, Center and Radius, or Size and RotationDeg.</summary>
        public static Shared.Map.SolidShape ReadShape(JsonNode row)
        {
            MapPoint center = row["Center"].Point();
            if (row["Shape"].Text() == "Circle")
            {
                return Shared.Map.SolidShape.Circle(center.X, center.Z, row["Radius"].Number());
            }

            MapPoint size = row["Size"].Point();
            return Shared.Map.SolidShape.Box(center.X, center.Z, size.X, size.Z, row["RotationDeg"].Number());
        }

        // Numbers the design has not settled are blank in their table and listed in TempValues, by row or for all rows ("*").
        private static void FillBlanks(JObject root)
        {
            if (root["TempValues"] is not JArray values)
            {
                throw new FormatException($"Map data is missing {MapFile}.TempValues.");
            }

            foreach (bool isForAllRows in new[] { false, true })
            {
                foreach (JToken value in values)
                {
                    string rowId = (string)value["RowID"];
                    if (rowId == "*" != isForAllRows || root[(string)value["Table"]] is not JArray rows)
                    {
                        continue;
                    }

                    FillBlank(rows, isForAllRows ? null : rowId, (string)value["Field"], value["Value"]);
                }
            }
        }

        private static void FillBlank(IEnumerable<JToken> rows, string rowId, string field, JToken value)
        {
            foreach (JToken row in rows)
            {
                bool isRow = rowId == null || (string)((JProperty)row.First).Value == rowId;
                if (isRow && row[field] != null && row[field].Type == JTokenType.Null)
                {
                    row[field] = value.DeepClone();
                }
            }
        }
    }
}
