using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Station;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// The plan of Station Ember. Collision, prompts, spawns and the gray-box are all built from it.
    /// The defaults follow the painted station (EMBER_Station_*.png) read at 37 px per u, the scale at
    /// which its walls are about 2.5 u high next to a 1 u character.
    /// </summary>
    [Serializable]
    public sealed class StationLayoutSettings
    {
        public const string Hub = "hub";

        [Tooltip("Height in u of walls that hide no floor.")]
        public float WallHeight = 2.5f;

        [Tooltip("Height in u of walls between the camera and a floor.")]
        public float LowWallHeight = 0.5f;

        public float WallThickness = 0.4f;

        [Tooltip("Reach in u of every E spot (UX U1.3: 1 u).")]
        public float InteractRange = 1f;

        // Screen up is +x+z: the +z side of the hub is the upper left of the picture, the +x side the upper right.
        public SpacePlan[] Spaces =
        {
            new(Hub, 0f, 0f, 14f, 14f, 3f),
            new(StationRooms.CryoPods, -4.7f, 13.75f, 8f, 7.5f, 2f),
            new(GameIds.RoomWorkshop, 4.7f, 13.75f, 8f, 7.5f, 2f),
            new(StationRooms.Airlock, 13.75f, 4.7f, 7.5f, 8f, 2f),
            new(StationRooms.Storage, 13.75f, -4.7f, 7.5f, 8f, 2f),
            new(GameIds.RoomComms, 4.7f, -13.75f, 8f, 7.5f, 2f),
            new(GameIds.RoomMooring, -4.7f, -13.75f, 8f, 7.5f, 2f),
            new(GameIds.RoomEngine, -14.25f, 0f, 8.5f, 10f, 2f),
            new(GameIds.RoomPort, 14.85f, -14.85f, 10f, 8f, 2f, -45f),
            new("way-" + StationRooms.CryoPods, -2.7f, 8.5f, 2.2f, 4f),
            new("way-" + GameIds.RoomWorkshop, 2.7f, 8.5f, 2.2f, 4f),
            new("way-" + StationRooms.Airlock, 8.5f, 2.7f, 4f, 2.2f),
            new("way-" + StationRooms.Storage, 8.5f, -2.7f, 4f, 2.2f),
            new("way-" + GameIds.RoomComms, 2.7f, -8.5f, 2.2f, 4f),
            new("way-" + GameIds.RoomMooring, -2.7f, -8.5f, 2.2f, 4f),
            new("way-" + GameIds.RoomEngine, -8.5f, 0f, 4f, 2.2f),
            new("way-" + GameIds.RoomPort, 8.4f, -8.4f, 9.4f, 2.2f, 0f, -45f)
        };

        // Sizes follow the prop scale sheet: pod 1.4 x 0.65 x 0.55, table 0.55 high, locker 1.2, fabricator 1.4 x 1.3.
        public FurniturePlan[] Furniture =
        {
            new(StationRooms.CryoPods, "pod-1", FurnitureKinds.CryoPod, -2f, 2.7f, 0.65f, 1.4f, 0.55f),
            new(StationRooms.CryoPods, "pod-2", FurnitureKinds.CryoPod, -0.8f, 2.7f, 0.65f, 1.4f, 0.55f),
            new(StationRooms.CryoPods, "pod-3", FurnitureKinds.CryoPodOpen, 0.4f, 2.7f, 0.65f, 1.4f, 0.4f),
            new(StationRooms.CryoPods, "pod-4", FurnitureKinds.CryoPod, 1.6f, 2.7f, 0.65f, 1.4f, 0.55f),
            new(StationRooms.CryoPods, "locker", FurnitureKinds.Locker, 3.7f, 0.6f, 0.5f, 1f, 1.2f),
            new(StationRooms.CryoPods, "bench", FurnitureKinds.Bench, -3.6f, 0f, 0.5f, 1.8f, 0.4f),
            new(StationRooms.CryoPods, "lamp", FurnitureKinds.Lamp, 3.9f, -0.6f, 0.12f, 0.7f, 1.7f),

            new(GameIds.RoomWorkshop, "workbench", FurnitureKinds.Workbench, 0f, 3.2f, 2.8f, 0.9f, 0.55f),
            FurniturePlan.Round(GameIds.RoomWorkshop, "bottle", FurnitureKinds.GasBottle, -1.8f, 3.2f, 0.5f, 0.8f),
            new(GameIds.RoomWorkshop, "cabinet", FurnitureKinds.Locker, 3.6f, 0.7f, 0.7f, 1.4f, 1.2f),
            new(GameIds.RoomWorkshop, "toolbox", FurnitureKinds.Toolbox, -3.6f, 0.6f, 0.5f, 0.8f, 0.4f),
            FurniturePlan.Debris(GameIds.RoomWorkshop, "debris-1", 1.8f, 0.2f, 0.9f, 0.5f),
            FurniturePlan.Debris(GameIds.RoomWorkshop, "debris-2", -1.4f, -0.8f, 0.5f, 0.7f),

            new(StationRooms.Airlock, "gate", FurnitureKinds.AirlockGate, 3.5f, 0f, 0.5f, 2.2f, 1.5f),
            new(StationRooms.Airlock, "bench", FurnitureKinds.Bench, 0f, 3.7f, 1.8f, 0.5f, 0.4f),
            new(StationRooms.Airlock, "suits", FurnitureKinds.Locker, 1.5f, 3.65f, 0.8f, 0.6f, 1.2f),
            new(StationRooms.Airlock, "lamp", FurnitureKinds.Lamp, -1.3f, 3.9f, 0.7f, 0.12f, 1.7f),

            new(StationRooms.Storage, "shelf", FurnitureKinds.Shelf, 3.35f, 0f, 0.7f, 3f, 1.2f),
            new(StationRooms.Storage, "crate-1", FurnitureKinds.Crate, 0.2f, 3.4f, 0.8f, 0.7f, 0.5f),
            new(StationRooms.Storage, "crate-2", FurnitureKinds.Crate, 1.2f, 3.4f, 0.8f, 0.7f, 0.75f),
            new(StationRooms.Storage, "crate-3", FurnitureKinds.Crate, 0.4f, -3.4f, 1.1f, 0.7f, 0.5f),
            new(StationRooms.Storage, "lamp", FurnitureKinds.Lamp, -1.3f, 3.9f, 0.7f, 0.12f, 1.7f),

            new(GameIds.RoomComms, "console", FurnitureKinds.Console, 3.4f, 0f, 0.8f, 2.4f, 1.1f),
            new(GameIds.RoomComms, "counter", FurnitureKinds.ShopCounter, 0f, -0.9f, 2.4f, 0.7f, 0.55f),
            new(GameIds.RoomComms, "crate", FurnitureKinds.Crate, 1.3f, 3.3f, 0.8f, 0.7f, 0.5f),
            FurniturePlan.Debris(GameIds.RoomComms, "debris-1", 1.6f, 1.3f, 0.7f, 0.5f),
            FurniturePlan.Debris(GameIds.RoomComms, "debris-2", -2.6f, -1f, 0.5f, 0.8f),

            new(GameIds.RoomMooring, "reel", FurnitureKinds.AnchorReel, 0f, -0.4f, 1.8f, 1.3f, 0.9f),
            FurniturePlan.Round(GameIds.RoomMooring, "bollard", FurnitureKinds.Bollard, 2.2f, -2f, 0.6f, 0.6f),
            new(GameIds.RoomMooring, "crate", FurnitureKinds.Crate, 3.5f, 0.4f, 0.7f, 0.9f, 0.5f),
            FurniturePlan.Debris(GameIds.RoomMooring, "debris-1", -2.2f, 1.2f, 0.9f, 0.5f),
            FurniturePlan.Debris(GameIds.RoomMooring, "debris-2", 1.6f, 1.9f, 0.5f, 0.5f),

            new(GameIds.RoomEngine, "engine-1", FurnitureKinds.Engine, -2.7f, -2.5f, 2.2f, 1.6f, 1.2f),
            new(GameIds.RoomEngine, "engine-2", FurnitureKinds.Engine, -2.7f, 0f, 2.2f, 1.6f, 1.2f),
            new(GameIds.RoomEngine, "engine-3", FurnitureKinds.Engine, -2.7f, 2.5f, 2.2f, 1.6f, 1.2f),
            new(GameIds.RoomEngine, "cell-1", FurnitureKinds.FuelCell, 0.4f, 4.55f, 0.6f, 0.5f, 0.9f),
            new(GameIds.RoomEngine, "cell-2", FurnitureKinds.FuelCell, 1.4f, 4.55f, 0.6f, 0.5f, 0.9f),
            new(GameIds.RoomEngine, "cell-3", FurnitureKinds.FuelCell, 3.9f, 2.4f, 0.5f, 0.6f, 0.9f),
            FurniturePlan.Debris(GameIds.RoomEngine, "debris-1", 0.6f, 2.4f, 0.9f, 0.6f),
            FurniturePlan.Debris(GameIds.RoomEngine, "debris-2", 1.4f, -2.2f, 0.5f, 0.8f),

            new(GameIds.RoomPort, "fabricator", FurnitureKinds.Fabricator, -1.6f, 0f, 1.4f, 1.4f, 1.3f),
            new(GameIds.RoomPort, "counter", FurnitureKinds.ShopCounter, 0.2f, 0f, 0.6f, 2.8f, 0.55f),
            FurniturePlan.Round(GameIds.RoomPort, "cooling", FurnitureKinds.CoolingUnit, -1.6f, 3.2f, 0.9f, 0.9f),
            new(GameIds.RoomPort, "waste", FurnitureKinds.Crate, -1.6f, -3.2f, 0.9f, 0.9f, 0.4f),
            new(GameIds.RoomPort, "gate-1", FurnitureKinds.DockGate, 4.8f, 0f, 0.4f, 2.2f, 1.4f),
            new(GameIds.RoomPort, "gate-2", FurnitureKinds.DockGate, 1.8f, 3.8f, 2f, 0.4f, 1.4f),
            new(GameIds.RoomPort, "gate-3", FurnitureKinds.DockGate, 1.8f, -3.8f, 2f, 0.4f, 0.4f),
            FurniturePlan.Debris(GameIds.RoomPort, "debris-1", 2.4f, 1.4f, 0.9f, 0.6f),
            FurniturePlan.Debris(GameIds.RoomPort, "debris-2", 2.8f, -1.6f, 0.6f, 0.6f)
        };

        public RoomSpotPlan[] Spots =
        {
            new(StationRooms.CryoPods, 0.4f, 2f),
            new(StationRooms.Airlock, 3.25f, 0f),
            new(StationRooms.Storage, 3f, 0f),
            new(GameIds.RoomMooring, 0f, 0.25f, 3f, 1.6f),
            new(GameIds.RoomWorkshop, 0f, 2.75f, 3.4f, -0.6f),
            new(GameIds.RoomComms, 0f, -0.55f, 3f, 1.3f),
            new(GameIds.RoomPort, -2.3f, 0f, 3.4f, 2f),
            new(GameIds.RoomEngine, -1.6f, 0f, 2.8f, 3f)
        };

        public SpawnPlan[] Spawns =
        {
            new(StationSpawn.Bed, StationRooms.CryoPods, 0.4f, 1.3f, 0f, -1f),
            new(StationSpawn.Airlock, StationRooms.Airlock, 2.4f, 0f, -1f, 0f),
            new(StationSpawn.Port, GameIds.RoomPort, -3f, 0f, -1f, 0f)
        };

        public ResidentPlan[] Residents =
        {
            new("Ingrid", GameIds.MilestoneIngrid, GameIds.RoomWorkshop, 2f, 1.9f, "stationviews.npc.ingrid", true),
            new("Linh", GameIds.MilestoneLinh, GameIds.RoomComms, 0f, -1.8f, "stationviews.npc.linh", false)
        };
    }
}
