using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Data
{
    internal static class CinderDataReader
    {
        // Only there so nobody leaves the space through the open entrance.
        private const double RimThickness = 4;

        public static CinderData Read(JsonNode map)
        {
            JsonNode scene = map["CinderScene"];
            MapPoint size = scene["Size"].Point();
            double height = scene["WallHeight"].Number();
            MapArea exit = scene["ExitTrigger"].Area();
            var data = new CinderData
            {
                Bounds = new MapArea(new MapPoint(exit.Min.X, 0), size),
                PlayerStart = scene["PlayerStart"].Point(),
                Solids = scene["Walls"].Map(row =>
                    new SolidData($"CINDER:{row["ObstacleID"].Text()}", "CinderWall", MapDataReader.ReadShape(row), height)),
                Doors = scene["Doors"].Map(row =>
                    new SolidData(row["DoorID"].Text(), "CinderDoor", MapDataReader.ReadShape(row["Collider"]), height)),
                Zones = scene["Zones"].Map(row => new CinderZone
                {
                    Id = row["ZoneID"].Text(), Name = row["ZoneName"].Text(), Area = row.Area()
                }),
                Props = scene["Props"].Map(row => new CinderProp
                {
                    Id = row["PropID"].Text(), Kind = row["PropType"].Text(), Position = row["Position"].Point()
                }),
                Hazards = scene["HazardPlacement"].Map(row => new HazardData
                {
                    Id = row["HazardPlacementID"].Text(),
                    ProfileId = row["HazardProfileID"].Text(),
                    Start = row["Start"].Point(),
                    End = row["End"].Point(),
                    PhaseOffset = row["PhaseOffset"].Number()
                }),
                Exit = exit,
                ExitSeconds = map["CinderEntrance"].Items()[0]["ExitHoldSeconds"].Number()
            };

            foreach (JsonNode prop in scene["Props"].Items())
            {
                if (prop["Collides"].Flag())
                {
                    data.Solids.Add(new SolidData(
                        $"CINDER:{prop["PropID"].Text()}", "CinderProp", MapDataReader.ReadShape(prop["Collider"]), height));
                }
            }

            SolidShape rim = SolidShape.Box(
                exit.Min.X - RimThickness / 2, size.Z / 2, RimThickness, size.Z + 2 * RimThickness, 0);
            data.Solids.Add(new SolidData("cinder-rim-west", "Invisible", rim, 0));
            data.Beacons = scene["Beacons"].Map(row => ReadBeacon(row, data.Doors));
            return data;
        }

        private static CinderBeacon ReadBeacon(JsonNode row, List<SolidData> doors)
        {
            const string AlwaysOn = "Luôn bật";
            const string AfterDoor = " đã mở";
            string id = row["BeaconID"].Text();
            string condition = row["ActiveWhen"].Text();
            string doorId = condition.EndsWith(AfterDoor, StringComparison.Ordinal)
                ? condition.Substring(0, condition.Length - AfterDoor.Length)
                : null;
            if (doorId == null ? condition != AlwaysOn : !doors.Exists(door => door.Id == doorId))
            {
                throw new FormatException($"Beacon {id} has an unknown ActiveWhen: {condition}.");
            }

            return new CinderBeacon { Id = id, Position = row["Position"].Point(), DoorId = doorId };
        }
    }
}
