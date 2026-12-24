using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>Joins the belt's shape file with the chunk, marker and landmark tables of the map file.</summary>
    internal sealed class BeltDataReader
    {
        private static readonly string[] s_fixturePrefixes = { "CUM-MOC", "SONG-TAU", "CINDER", "EMBER", "station-hull" };

        private readonly JsonNode _map;
        private readonly JsonNode _shape;
        private readonly MapNames _names;
        private readonly IContentDatabase _content;

        public BeltDataReader(JsonNode map, JsonNode shape, MapNames names, IContentDatabase content)
        {
            _map = map;
            _shape = shape;
            _names = names;
            _content = content;
        }

        public BeltData Read()
        {
            JsonNode layout = _map["MapLayout"].Items().Find(row => row["GenerationMode"].Text() == "AnchoredProcedural");
            JsonNode bounds = _map["MapBounds"];
            JsonNode entrance = _map["CinderEntrance"].Items()[0];
            JsonNode cache = _map["OxygenCache"].Items()[0];
            string cacheId = cache["OxygenCacheID"].Text();
            JsonNode belly = _shape["Belly"];
            double corridorWidth = _map["ExtractionProfile"].Items()[0]["CorridorWidth"].Number();
            MapArea corridor = _shape["Corridor"].Area();
            double width = layout["ChunkWidth"].Number();
            double depth = layout["ChunkHeight"].Number();
            JsonNode settings = _map["GeneratorSettings"];

            var data = new BeltData
            {
                Outline = ReadOutline(_shape["Outline"], corridor.Min.X, -corridorWidth),
                Holes = _shape["Holes"].Map(ReadOutline),
                DepthAreas = _shape["DepthAreas"].Fields().ConvertAll(field => new DepthArea(field.Key, field.Value.Map(ReadOutline))),
                KeelInterior = ReadOutline(belly["Interior"]),
                KeelCenter = belly["Hull"]["Center"].Point(),
                ChunkWidth = width,
                ChunkDepth = depth,
                GridOriginZ = _shape["Grid"]["OriginZ"].Number(),
                Cells = _shape["Grid"]["Cells"].Map(ReadCell),
                MainRoutes = _shape["MainRoutes"].Map(ReadRoute),
                SideRoutes = _shape["SideRoutes"].Map(ReadRoute),
                CinderClearing = _shape["ClearZones"].Items()[0].Area(),
                Pockets = _shape["Pockets"].Map(ReadPocket),
                Chunks = ChunkMirror.Expand(
                    ReadChunks(), width, depth, settings["MirrorSuffix"].Text(), settings["MirrorSuffixEastWest"].Text()),
                Sights = _map["SightMark"].Map(row => new SightData
                {
                    Kind = row["Kind"].Text(),
                    Size = row["Size"].Point(),
                    RotationDegrees = row["RotationDeg"].Number(),
                    Height = row["Height"].Number()
                }),
                Fixtures = _shape["Solids"].Map(ReadSolid),
                Example = ReadExample(),
                Spawns = new SpawnSettingsReader(_map, _content).Read(),
                Corridor = new MapArea(new MapPoint(-corridorWidth, corridor.Min.Z), corridor.Max),
                PlayerStart = bounds["PlayerStart"].Point(),
                PlayerFacingDegrees = bounds["PlayerFacingDeg"].Number(),
                CacheAmount = _content.NumberOr(cache["RestoreAmount"].Number(), "OxygenCache", cacheId, "RestoreAmount"),
                CacheHoldSeconds = _content.NumberOr(cache["UseDuration"].Number(), "OxygenCache", cacheId, "UseDuration"),
                CacheUseLimit = (int)_content.NumberOr(cache["UseLimitPerTrip"].Number(), "OxygenCache", cacheId, "UseLimitPerTrip"),
                CinderEntrance = entrance["EnterTrigger"].Area(),
                CinderEnterSeconds = entrance["EnterHoldSeconds"].Number(),
                CinderReturn = entrance["ReturnPosition"].Point(),
                CinderReturnFacingDegrees = entrance["ReturnFacingDeg"].Number()
            };

            double height = 0;
            foreach (SolidData solid in data.Fixtures)
            {
                height = Math.Max(height, solid.Height);
            }

            MapArea shatterline = bounds["Shatterline"].Area();
            data.Fixtures.Add(Block("station-hull", "Hull", bounds["StationHull"].Area(), height));
            data.Fixtures.Add(Block("shatterline", "Shatterline", shatterline, height));
            data.Rim = ReadRim(bounds["OpenRim"]);
            data.Bounds = OuterBounds(data.Outline, data.Rim, shatterline);
            data.Places = ReadPlaces(layout["MapLayoutID"].Text());
            return data;
        }

        private static SolidData Block(string id, string kind, MapArea area, double height)
        {
            return new SolidData(id, kind, SolidShape.Box(area.CenterX, area.CenterZ, area.Width, area.Depth, 0), height, IsFixture(id));
        }

        // Shatterline only closes part of the east side, so the free strip has to fit there as well.
        private static MapArea OuterBounds(MapOutline outline, RimData rim, MapArea shatterline)
        {
            double margin = rim.CalmWidth + rim.HardLimitDistance;
            return new MapArea(
                new MapPoint(outline.MinX - margin, outline.MinZ - margin),
                new MapPoint(Math.Max(shatterline.Max.X, outline.MaxX + margin), outline.MaxZ + margin));
        }

        private static MapOutline ReadOutline(JsonNode points)
        {
            return ReadOutline(points, double.NaN, double.NaN);
        }

        /// <summary>Reads a ring, moving the points on one x line: the corridor's mouth follows its width.</summary>
        private static MapOutline ReadOutline(JsonNode points, double fromX, double toX)
        {
            List<MapPoint> ring = points.Map(point => point.Point());
            var x = new double[ring.Count];
            var z = new double[ring.Count];
            for (int i = 0; i < ring.Count; i++)
            {
                x[i] = ring[i].X == fromX ? toX : ring[i].X;
                z[i] = ring[i].Z;
            }

            return new MapOutline(x, z);
        }

        private static List<MapPoint> ReadRoute(JsonNode route)
        {
            return route.Map(point => point.Point());
        }

        private static BeltCell ReadCell(JsonNode row)
        {
            MapPoint position = row["GridPosition"].Point();
            string kind = row["Kind"].Text();
            bool isHandMade = kind == "tay" && row.Optional("Pocket").IsMissing;
            return new BeltCell
            {
                Column = (int)position.X,
                Row = (int)position.Z,
                Depth = row["DepthTag"].Text(),
                TakesChunk = kind == "ghep",
                FreeSpots = isHandMade ? row["Points"].Map(point => point.Point()) : new List<MapPoint>()
            };
        }

        private PocketData ReadPocket(JsonNode row)
        {
            JsonNode neck = row.Optional("Neck");
            return new PocketData
            {
                Id = row["PocketID"].Text(),
                Name = row["Name"].Text(),
                Depth = row["DepthTag"].Text(),
                Mouths = row["Mouths"].Map(mouth => new PocketOpening(mouth["Center"].Point(), mouth["Width"].Number() / 2)),
                Rooms = row["Rooms"].Map(room =>
                {
                    MapPoint radii = room["Radii"].Point();
                    return new PocketOpening(room["Center"].Point(), Math.Max(radii.X, radii.Z));
                }),
                Plugs = neck.IsMissing ? new List<MapPoint>() : neck["Plugs"].Map(point => point.Point())
            };
        }

        private static SolidData ReadSolid(JsonNode row)
        {
            string id = row["ObstacleID"].Text();
            return new SolidData(id, row["Kind"].Text(), MapDataReader.ReadShape(row), row["Height"].Number(), IsFixture(id));
        }

        private static bool IsFixture(string id)
        {
            return Array.Exists(s_fixturePrefixes, prefix => id.StartsWith(prefix, StringComparison.Ordinal));
        }

        private static string TextOrNull(JsonNode node)
        {
            return node.IsMissing ? null : node.Text();
        }

        private static RimData ReadRim(JsonNode row)
        {
            return new RimData
            {
                CalmWidth = row["CalmWidth"].Number(),
                PushSpeed = row["PushSpeed"].Number(),
                RampSeconds = row["RampTime"].Number(),
                TargetDepth = row["TargetDepth"].Number(),
                ReleaseDepth = row["ReleaseDepth"].Number(),
                ReleaseDeceleration = row["ReleaseDeceleration"].Number(),
                SideRatio = row["SideRatio"].Number(),
                SideDeadZone = row["SideDeadZone"].Number(),
                InputFactor = row["InputFactor"].Number(),
                HardLimitDistance = row["HardLimitDistance"].Number()
            };
        }

        private ExampleMapData ReadExample()
        {
            JsonNode example = _shape["Example"];
            return new ExampleMapData
            {
                Solids = example["Solids"].Map(ReadSolid),
                Nodes = example["Nodes"].Map(row => new PlacedPoint(
                    row["NodeID"].Text(), row["ContentID"].Text(), row["Position"].Point(), TextOrNull(row.Optional("Scope")))),
                Hazards = example["Hazards"].Map(row => new HazardData
                {
                    Id = row["HazardPlacementID"].Text(),
                    ProfileId = row["HazardProfileID"].Text(),
                    Start = row["Start"].Point(),
                    End = row["End"].Point(),
                    Scope = TextOrNull(row.Optional("Scope"))
                }),
                Beacons = example["Beacons"].Map(row => new PlacedPoint(row["BeaconID"].Text(), null, row["Position"].Point())),
                Caches = example["Caches"].Map(row => new PlacedPoint(
                    row["CacheID"].Text(), null, row["Position"].Point(), TextOrNull(row.Optional("Scope"))))
            };
        }

        private List<ChunkData> ReadChunks()
        {
            var chunks = new List<ChunkData>();
            var byId = new Dictionary<string, ChunkData>();
            foreach (JsonNode row in _map["ChunkDefinition"].Items())
            {
                // Anchors and landmark clusters are part of the fixed shape already.
                if (row["IsAnchor"].Flag() || !row.Optional("ClusterID").IsMissing)
                {
                    continue;
                }

                string id = row["ChunkDefinitionID"].Text();
                var chunk = new ChunkData
                {
                    Id = id,
                    RootId = id,
                    Type = row["ChunkType"].Text(),
                    IsHighRisk = row["RiskTag"].Text() == "High",
                    MaxUses = row["MaxUsesPerLayout"].Int(),
                    DepthTags = ReadTexts(row["DepthTags"]),
                    Obstacles = row["Obstacles"].Map(ReadObstacle),
                    Markers = new List<ChunkMarker>()
                };
                chunks.Add(chunk);
                byId.Add(id, chunk);
            }

            ReadMarkers(byId);
            foreach (JsonNode row in _map["SightMark"].Items())
            {
                if (byId.TryGetValue(row["ChunkID"].Text(), out ChunkData chunk) && !chunk.SightPosition.HasValue)
                {
                    chunk.SightPosition = row["LocalPosition"].Point();
                }
            }

            return chunks;
        }

        private void ReadMarkers(Dictionary<string, ChunkData> chunks)
        {
            var hazards = new Dictionary<string, List<HazardData>>();
            foreach (JsonNode row in _map["SpawnMarker"].Items())
            {
                if (!chunks.TryGetValue(row["ChunkID"].Text(), out ChunkData chunk))
                {
                    continue;
                }

                string id = row["SpawnMarkerID"].Text();
                JsonNode mirror = row.Optional("Mirror");
                var marker = new ChunkMarker
                {
                    Name = LocalName(id),
                    Type = row["MarkerType"].Text(),
                    Position = row["LocalPosition"].Point(),
                    HabitatTags = ReadTexts(row["HabitatTags"]),
                    Hazards = new List<HazardData>(),
                    MirrorPosition = mirror.IsMissing ? (MapPoint?)null : mirror["LocalPosition"].Point()
                };
                chunk.Markers.Add(marker);
                hazards.Add(id, marker.Hazards);
            }

            foreach (JsonNode row in _map["HazardPlacement"].Items())
            {
                if (!hazards.TryGetValue(row["SpawnMarkerID"].Text(), out List<HazardData> options))
                {
                    continue;
                }

                JsonNode mirror = row.Optional("Mirror");
                options.Add(new HazardData
                {
                    Id = LocalName(row["HazardPlacementID"].Text()),
                    ProfileId = row["HazardProfileID"].Text(),
                    Start = row["Start"].Point(),
                    End = row["End"].Point(),
                    Mirror = mirror.IsMissing ? null : new HazardData { Start = mirror["Start"].Point(), End = mirror["End"].Point() }
                });
            }
        }

        private static ChunkObstacle ReadObstacle(JsonNode row)
        {
            bool isCircle = row["Shape"].Text() == "Circle";
            return new ChunkObstacle
            {
                Id = row["ObstacleID"].Text(),
                Kind = row["Kind"].Text(),
                IsCircle = isCircle,
                Center = row["Center"].Point(),
                Radius = isCircle ? row["Radius"].Number() : 0,
                Size = isCircle ? default : row["Size"].Point(),
                RotationDegrees = isCircle ? 0 : row["RotationDeg"].Number(),
                Height = row["Height"].Number()
            };
        }

        private static List<string> ReadTexts(JsonNode list)
        {
            return list.Map(item => item.Text());
        }

        // Ids read "G-M01:R1": the chunk, then the name inside it.
        private static string LocalName(string id)
        {
            return id.Substring(id.IndexOf(':') + 1);
        }

        private List<PlaceData> ReadPlaces(string layoutId)
        {
            List<PlaceData> places = _map["Landmark"].Items().FindAll(row => row["LayoutID"].Text() == layoutId).ConvertAll(row =>
            {
                JsonNode radius = row.Optional("DiscoveryRadius");
                MapPoint position = row["Position"].Point();
                return new PlaceData
                {
                    Id = row["LandmarkID"].Text(),
                    Kind = row["LandmarkType"].Text(),
                    From = position,
                    To = position,
                    DiscoveryRadius = radius.IsMissing ? 0 : radius.Number()
                };
            });
            foreach (JsonNode row in _shape["Areas"].Items())
            {
                string name = row["Name"].Text();
                MapPoint position = row["LabelPosition"].Point();
                places.Add(Named(name, new PlaceData { Id = $"AREA:{name}", Kind = "AreaLabel", From = position, To = position }));
            }

            foreach (JsonNode row in _map["MapPlace"].Items())
            {
                if (row.Optional("Path").IsMissing)
                {
                    continue;
                }

                List<MapPoint> path = ReadRoute(row["Path"]);
                places.Add(Named(row["Name"].Text(), new PlaceData
                {
                    Id = $"PLACE:{row["MapPlaceID"].Text()}",
                    Kind = row["MapDisplayElementID"].Text(),
                    From = path[0],
                    To = path[path.Count - 1],
                    DiscoveryRadius = row["DiscoveryRadius"].Number()
                }));
            }

            foreach (JsonNode row in _map["MapPlace"].Items())
            {
                if (row["MapPlaceID"].Text() == "POCKET-MOUTH")
                {
                    AddPockets(places, row["DiscoveryRadius"].Number());
                }
            }

            return places;
        }

        // One mark per mouth: coming near any of them names the pocket.
        private void AddPockets(List<PlaceData> places, double discoveryRadius)
        {
            foreach (PocketData pocket in _shape["Pockets"].Map(ReadPocket))
            {
                for (int i = 0; i < pocket.Mouths.Count; i++)
                {
                    MapPoint mouth = pocket.Mouths[i].Center;
                    places.Add(Named(pocket.Name, new PlaceData
                    {
                        Id = i == 0 ? pocket.Id : $"{pocket.Id}:{i + 1}",
                        PocketId = pocket.Id,
                        From = mouth,
                        To = mouth,
                        DiscoveryRadius = discoveryRadius
                    }));
                }
            }
        }

        private PlaceData Named(string designName, PlaceData place)
        {
            (place.Name, place.Note) = _names.Of(designName);
            return place;
        }
    }
}
