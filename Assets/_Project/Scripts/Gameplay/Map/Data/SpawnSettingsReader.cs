using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>Joins the generator's rules in the map file with SpawnEntry.csv and the density numbers of the tables.</summary>
    internal sealed class SpawnSettingsReader
    {
        private const string StationChunk = "AN-EMBER";

        private static readonly string[] s_depths = { "Near", "Mid", "Far" };

        private readonly JsonNode _map;
        private readonly IContentDatabase _content;

        public SpawnSettingsReader(JsonNode map, IContentDatabase content)
        {
            _map = map;
            _content = content;
        }

        public SpawnSettings Read()
        {
            JsonNode rules = _map["SpawnRules"].Items()[0];
            JsonNode profile = _map["SpawnProfile"].Items()[0];
            var settings = new SpawnSettings
            {
                Depths = new List<DepthRules>(),
                Entries = ReadEntries(),
                ResourceFillRatio = ProfileNumber(profile, "ResourceMarkerFillRatio"),
                CreatureFillRatio = ProfileNumber(profile, "CreatureMarkerFillRatio"),
                ScrapMaxRatio = profile["ScrapMaxRatio"].Number(),
                MaxClusterSize = profile["MaxClusterSize"].Int(),
                ClusterRadius = profile["ClusterRadius"].Number(),
                HazardFirstChunkType = rules["HazardFirstChunkType"].Text(),
                HazardBeaconDistance = rules["HazardBeaconMinDistance"].Number(),
                CacheResourceDistance = rules["CacheResourceMinDistance"].Number(),
                BeaconColumnGap = _map["GeneratorSettings"]["BeaconMinColumnGap"].Int(),
                CreaturePlacement = ReadPlacement(rules),
                RequiredNodeDepths = rules["RequiredNodes"]["DepthTags"].Map(tag => tag.Text()),
                RequiredNodes = rules["RequiredNodes"]["MinCount"].Map(row => (row["ContentID"].Text(), row["Count"].Int())),
                GroupSizes = new Dictionary<string, (int, int)>(),
                HazardShapes = new Dictionary<string, (double, bool)>(),
                LooseNodes = new HashSet<string>()
            };

            foreach (string depth in s_depths)
            {
                settings.Depths.Add(ReadDepth(depth, profile, rules));
            }

            foreach (JsonNode row in _map["CreatureToken"].Items())
            {
                settings.GroupSizes.Add(row["CreatureTokenID"].Text(), (row["GroupMin"].Int(), row["GroupMax"].Int()));
            }

            foreach (JsonNode row in _map["HazardProfile"].Items())
            {
                bool isDrifting = row["Shape"].Text() == "Circle";
                double width = isDrifting ? row["Radius"].Number() * 2 : row["Width"].Number();
                settings.HazardShapes.Add(row["HazardProfileID"].Text(), (width, isDrifting));
            }

            foreach (ResourceNodeDef node in _content.ResourceNodes.All)
            {
                if (node.Kind == "Loose")
                {
                    settings.LooseNodes.Add(node.Id);
                }
            }

            return settings;
        }

        private CreaturePlacementRules ReadPlacement(JsonNode rules)
        {
            var stationGroups = new List<(string, int)>();
            List<JsonNode> scopes = _map["SpawnEntryScope"].Items();
            foreach (JsonNode row in _map["SpawnEntry"].Items())
            {
                string id = row["SpawnEntryID"].Text();
                bool isAtStation = scopes.Exists(scope => scope["SpawnEntryID"].Text() == id
                    && !scope.Optional("ChunkID").IsMissing && scope["ChunkID"].Text() == StationChunk);
                if (isAtStation && row["ContentType"].Text() == "CreatureDefinition" && row["MinCount"].Int() > 0)
                {
                    stationGroups.Add((row["ContentID"].Text(), row["MinCount"].Int()));
                }
            }

            return new CreaturePlacementRules
            {
                ObstacleClearance = rules["CreatureObstacleClearance"].Number(),
                Attackers = new HashSet<string>(rules["AttackerContentIDs"].Map(id => id.Text())),
                AttackerStationDistance = rules["AttackerMinDistanceFromEmber"].Number(),
                StationGroups = stationGroups,
                StationDistance = Span(rules["EmberCreatureDistance"]),
                StationFanDegrees = rules["EmberCreatureAngle"].Number(),
                EmberRadius = rules["CreatureEmberRadius"].Number(),
                EmberGroupMax = rules["CreatureEmberGroupMax"].Int(),
                EmberGroupSize = rules["CreatureEmberGroupSize"].Int(),
                FullDistance = rules["CreatureFullDistance"].Number(),
                RouteSpacing = rules["CreatureRouteSpacing"].Number(),
                RouteFillRatio = rules["CreatureRouteFillRatio"].Number(),
                RouteOffset = Span(rules["CreatureRouteOffset"]),
                MinSpacing = rules["CreatureMinSpacing"].Number(),
                SpreadCandidates = rules["CreatureSpreadCandidates"].Int()
            };
        }

        private static (double, double) Span(JsonNode pair)
        {
            List<JsonNode> ends = pair.Items();
            return (ends[0].Number(), ends[1].Number());
        }

        private DepthRules ReadDepth(string depth, JsonNode profile, JsonNode rules)
        {
            var typeWeights = new Dictionary<string, double>();
            foreach (KeyValuePair<string, JsonNode> weight in _map["GeneratorSettings"]["ZoneTypeWeights"][depth].Fields())
            {
                typeWeights.Add(weight.Key, _content.NumberOr(weight.Value.Number(), "ChunkTypeWeight", depth, weight.Key));
            }

            var groupLimits = new Dictionary<string, int>();
            foreach (JsonNode limit in rules["MaxGroupsPerChunk"].Items())
            {
                if (limit["DepthTag"].Text() == depth)
                {
                    groupLimits.Add(limit["ContentID"].Text(), limit["Count"].Int());
                }
            }

            return new DepthRules
            {
                Depth = depth,
                Density = ProfileNumber(profile, $"DensityMultiplier{depth}"),
                HazardChunkRatio = ProfileNumber(profile, $"HazardChunkRatio{depth}"),
                CacheCount = rules["CacheDepthTags"].Items().FindAll(tag => tag.Text() == depth).Count,
                OreBonus = profile.Optional($"OreBonus{depth}").IsMissing ? 0 : ProfileNumber(profile, $"OreBonus{depth}"),
                TypeWeights = typeWeights,
                MaxGroupsPerCell = groupLimits
            };
        }

        private double ProfileNumber(JsonNode profile, string field)
        {
            return _content.NumberOr(profile[field].Number(), "SpawnProfile", profile["SpawnProfileID"].Text(), field);
        }

        private List<SpawnRuleData> ReadEntries()
        {
            var entries = new List<SpawnRuleData>();
            List<JsonNode> scopes = _map["SpawnEntryScope"].Items();
            foreach (JsonNode row in _map["SpawnEntry"].Items())
            {
                string id = row["SpawnEntryID"].Text();
                if (!_content.SpawnEntries.TryGet(id, out SpawnEntryDef entry))
                {
                    throw new FormatException($"SpawnEntry.csv has no row {id} from {MapDataReader.MapFile}.SpawnEntry.");
                }

                // Weight 0 marks the fixed content of landmarks, which the example map already places.
                if (entry.Weight <= 0f)
                {
                    continue;
                }

                entries.Add(new SpawnRuleData
                {
                    ContentId = entry.ContentId,
                    IsCreature = entry.ContentType == "CreatureDefinition",
                    Weight = ContentNumbers.Exact(entry.Weight),
                    PhaseIds = new List<string>(entry.PhaseIds),
                    HabitatTags = row["RequiredHabitatTags"].Map(tag => tag.Text()),
                    DepthTags = row["DepthTags"].Map(tag => tag.Text()),
                    ChunkTypes = scopes
                        .FindAll(scope => scope["SpawnEntryID"].Text() == id && !scope.Optional("ChunkType").IsMissing)
                        .ConvertAll(scope => scope["ChunkType"].Text())
                });
            }

            return entries;
        }
    }
}
