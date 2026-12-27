using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Station;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// The plan of Station Ember on the play plane. Collision, prompts, spawns, light and the gray-box are
    /// all built from it. Room pictures and the lamps of LightSource.csv use the same coordinates, so a
    /// floor moved here has to move there too.
    /// </summary>
    [Serializable]
    public sealed class StationLayoutSettings
    {
        public const string Hub = "hub";

        private const float Corner = 0.29f;

        [Tooltip("Height in u of walls that hide no floor.")]
        public float WallHeight = 2.4f;

        [Tooltip("Height in u of walls between the camera and a floor.")]
        public float LowWallHeight = 0.5f;

        public float WallThickness = 0.4f;

        [Tooltip("Part of the shorter side cut off each corner of a roof; floors have their own.")]
        [Range(0f, 0.5f)] public float CornerShare = Corner;

        [Tooltip("How far the roof reaches over the floor, u.")]
        public float RimWidth = 0.55f;

        [Tooltip("The same for floors given by corners: their roof is the floor this many times larger.")]
        public float RimScale = 1.1375f;

        [Tooltip("Reach in u of every E spot. The nearest one wins.")]
        public float InteractRange = 1.509f;

        // Screen up is +x+z: the +z side of the hub is the upper left of the picture, the +x side the upper right.
        public SpacePlan[] Spaces =
        {
            SpacePlan.Between(Hub, -8.15f, -2.55f, 1.35f, 6.95f, Corner),
            SpacePlan.Between(StationRooms.CryoPods, -7.7f, 7.7f, -3.8f, 11.8f, Corner),
            SpacePlan.Between(GameIds.RoomWorkshop, -2.85f, 7.85f, 0.9f, 11.95f, Corner),
            SpacePlan.Between(StationRooms.Airlock, 2.85f, 2.55f, 6.35f, 5.45f, Corner),
            SpacePlan.Between(StationRooms.Storage, 2.85f, -1.5f, 6.2f, 1.5f, Corner),
            SpacePlan.Between(GameIds.RoomComms, -2.85f, -7.7f, 1.2f, -3.45f, Corner),
            SpacePlan.Between(GameIds.RoomMooring, -7.85f, -7.85f, -3.8f, -4.1f, Corner),
            SpacePlan.Between(GameIds.RoomEngine, -14.5f, -1.8f, -9.5f, 3.3f, Corner),
            SpacePlan.Of(GameIds.RoomPort, new(2.509f, -4.691f), new(1.837f, -7.291f), new(7.301f, -12.755f), new(8.944f, -12.398f),
                new(11.944f, -9.398f), new(12.327f, -7.6f), new(6.735f, -2.008f), new(4.873f, -2.327f)),
            // A little wider than the painted doors, so nobody gets caught on a frame.
            SpacePlan.Between("way-" + StationRooms.CryoPods, -6.3f, 5.9f, -4.9f, 8.1f),
            SpacePlan.Between("way-" + GameIds.RoomWorkshop, -1.55f, 5.6f, -0.15f, 8.1f),
            SpacePlan.Between("way-" + StationRooms.Airlock, 0.8f, 3.2f, 3.2f, 4.6f),
            SpacePlan.Between("way-" + StationRooms.Storage, 0.4f, -0.55f, 3.1f, 0.85f),
            SpacePlan.Between("way-" + GameIds.RoomComms, -2.05f, -4.2f, -0.65f, -1.6f),
            SpacePlan.Between("way-" + GameIds.RoomMooring, -6.2f, -4.6f, -4.8f, -1.6f),
            SpacePlan.Between("way-" + GameIds.RoomEngine, -9.9f, 0.1f, -7.8f, 1.5f),
            new("way-" + GameIds.RoomPort, 1.64f, -2.73f, 4.55f, 1.5f, 0f, -45f)
        };

        public FurniturePlan[] Furniture =
        {
            FurniturePlan.Between(Hub, "desk", FurnitureKinds.Desk, -4.67f, -2.47f, -2.07f, -1.72f, 0.9f),
            FurniturePlan.Between(Hub, "server", FurnitureKinds.Server, -8.31f, 1.54f, -7.36f, 3.74f, 1f),
            FurniturePlan.Between(Hub, "drone-bay", FurnitureKinds.DroneBay, -7.78f, 3.54f, -6.78f, 4.84f, 1.5f),
            FurniturePlan.Between(Hub, "holo-table", FurnitureKinds.HoloTable, -4.45f, 1.62f, -2.35f, 2.97f, 0.55f),
            FurniturePlan.Stool(Hub, "stool-1", -5.01f, 2.65f, 0.36f, 0.5f, FurnitureShow.Always),
            FurniturePlan.Stool(Hub, "stool-2", -3.01f, 0.87f, 0.36f, 0.5f, FurnitureShow.Always),
            FurniturePlan.Stool(Hub, "stool-3", -3.84f, 3.46f, 0.36f, 0.5f, FurnitureShow.WhenWorking),
            FurniturePlan.Stool(Hub, "stool-4", -1.77f, 1.83f, 0.36f, 0.5f, FurnitureShow.WhenWorking),

            FurniturePlan.Between(StationRooms.CryoPods, "pod-1", FurnitureKinds.CryoPodOpen, -7.58f, 9.45f, -6.92f, 11f, 0.4f),
            FurniturePlan.Between(StationRooms.CryoPods, "pod-2", FurnitureKinds.CryoPod, -6.63f, 9.45f, -5.97f, 11f, 0.55f),
            FurniturePlan.Between(StationRooms.CryoPods, "pod-3", FurnitureKinds.CryoPod, -5.68f, 9.45f, -5.02f, 11f, 0.55f),
            FurniturePlan.Between(StationRooms.CryoPods, "pod-4", FurnitureKinds.CryoPod, -4.73f, 9.45f, -4.07f, 11f, 0.55f),

            FurniturePlan.Between(GameIds.RoomWorkshop, "furnace", FurnitureKinds.Furnace, -2.7f, 10.8f, -1.9f, 11.7f, 1.2f),
            FurniturePlan.Between(GameIds.RoomWorkshop, "workbench", FurnitureKinds.Workbench, -1.8f, 10.8f, 0.1f, 11.8f, 0.55f),
            FurniturePlan.Between(GameIds.RoomWorkshop, "printer", FurnitureKinds.Fabricator, 0.15f, 9.5f, 0.85f, 10.5f, 0.9f),
            FurniturePlan.Between(GameIds.RoomWorkshop, "shelf", FurnitureKinds.Shelf, 0.4f, 8.6f, 0.9f, 9.3f, 1.2f),
            FurniturePlan.Debris(GameIds.RoomWorkshop, "debris-1", -2.1f, 9.5f, 0.7f, 0.5f),
            FurniturePlan.Debris(GameIds.RoomWorkshop, "debris-2", -0.4f, 10.1f, 0.5f, 0.6f),

            FurniturePlan.Between(StationRooms.Airlock, "gate", FurnitureKinds.AirlockGate, 6f, 3.1f, 6.4f, 4.9f, 1.5f),
            FurniturePlan.Between(StationRooms.Airlock, "suits", FurnitureKinds.Bench, 3.3f, 4.85f, 5f, 5.45f, 0.55f),
            FurniturePlan.Between(StationRooms.Airlock, "console", FurnitureKinds.Console, 5f, 4.9f, 5.6f, 5.4f, 1f),
            FurniturePlan.Between(StationRooms.Airlock, "hose", FurnitureKinds.Crate, 3.2f, 2.33f, 3.6f, 2.73f, 0.8f),
            FurniturePlan.Between(StationRooms.Airlock, "bottles", FurnitureKinds.GasBottle, 3.88f, 2.24f, 4.48f, 2.54f, 0.9f),
            FurniturePlan.Between(StationRooms.Airlock, "machine", FurnitureKinds.Server, 4.82f, 2.13f, 5.62f, 2.63f, 0.6f),

            FurniturePlan.Between(StationRooms.Storage, "shelf", FurnitureKinds.Shelf, 5.55f, -1f, 6.15f, 1f, 1.2f),
            FurniturePlan.Between(StationRooms.Storage, "conveyor", FurnitureKinds.Workbench, 2.94f, -2.08f, 4.94f, -1.48f, 1.1f),

            FurniturePlan.Between(GameIds.RoomComms, "console", FurnitureKinds.Console, 0.5f, -6.6f, 1.2f, -4.7f, 0.9f),
            FurniturePlan.Between(GameIds.RoomComms, "cabinet", FurnitureKinds.Server, -1.78f, -8.28f, 0.02f, -7.48f, 1.1f),
            FurniturePlan.Between(GameIds.RoomComms, "counter", FurnitureKinds.ShopCounter, -3.4f, -6.3f, -0.96f, -5.6f, 1.5f),
            FurniturePlan.Debris(GameIds.RoomComms, "debris-1", 0f, -4.4f, 0.7f, 0.5f),

            FurniturePlan.Between(GameIds.RoomMooring, "winch", FurnitureKinds.AnchorReel, -7.08f, -6.98f, -5.38f, -5.48f, 1.7f),
            FurniturePlan.Between(GameIds.RoomMooring, "pulley", FurnitureKinds.Pulley, -6.43f, -8.22f, -5.63f, -7.42f, 1.2f),
            FurniturePlan.Between(GameIds.RoomMooring, "cabinet", FurnitureKinds.Locker, -4.2f, -6.4f, -3.8f, -5f, 1.2f),
            FurniturePlan.Debris(GameIds.RoomMooring, "debris-1", -4.9f, -6.6f, 0.6f, 0.5f),

            // The engines go on through the wall into the hull; only what shows inside stands here.
            FurniturePlan.Between(GameIds.RoomEngine, "engine-1", FurnitureKinds.Engine, -14.9f, -2.01f, -13.61f, -0.54f, 1.2f),
            FurniturePlan.Between(GameIds.RoomEngine, "engine-2", FurnitureKinds.Engine, -14.9f, -0.54f, -13.79f, 0.74f, 1.2f),
            FurniturePlan.Between(GameIds.RoomEngine, "engine-3", FurnitureKinds.Engine, -14.9f, 0.74f, -13.74f, 2.24f, 1.2f),
            FurniturePlan.Between(GameIds.RoomEngine, "cooler-1", FurnitureKinds.CoolingUnit, -11.93f, -2.08f, -11.33f, -1.48f, 1.1f),
            FurniturePlan.Between(GameIds.RoomEngine, "cooler-2", FurnitureKinds.CoolingUnit, -11.84f, -1.02f, -11.24f, -0.42f, 1.1f),
            FurniturePlan.Between(GameIds.RoomEngine, "cooler-3", FurnitureKinds.CoolingUnit, -11.9f, -0.13f, -11.3f, 0.47f, 1.1f),
            FurniturePlan.Between(GameIds.RoomEngine, "cooler-4", FurnitureKinds.CoolingUnit, -11.84f, 0.77f, -11.24f, 1.37f, 1.1f),
            // Shorter than its picture: this is the only way round to the engines.
            FurniturePlan.Between(GameIds.RoomEngine, "cooler-5", FurnitureKinds.CoolingUnit, -11.84f, 1.57f, -11.24f, 1.87f, 1.1f),
            FurniturePlan.Stool(GameIds.RoomEngine, "chair", -12.21f, 2.24f, 0.5f, 0.5f, FurnitureShow.Always),
            FurniturePlan.Debris(GameIds.RoomEngine, "debris-1", -10.4f, 2.1f, 0.6f, 0.5f),

            FurniturePlan.Between(GameIds.RoomPort, "sorter", FurnitureKinds.Fabricator, 3.17f, -8.21f, 5.47f, -5.61f, 2f),
            FurniturePlan.Between(GameIds.RoomPort, "order-board", FurnitureKinds.Console, 4.97f, -9.08f, 5.77f, -7.08f, 1.1f),
            FurniturePlan.Gate(GameIds.RoomPort, "gate-1", 9.35f, -5f, -45f),
            FurniturePlan.Gate(GameIds.RoomPort, "gate-2", 10.2f, -10.7f, 45f),
            FurniturePlan.Gate(GameIds.RoomPort, "gate-3", 5.75f, -10.75f, -45f),
            FurniturePlan.Debris(GameIds.RoomPort, "debris-1", 7.6f, -7.2f, 0.9f, 0.6f),
            FurniturePlan.Debris(GameIds.RoomPort, "debris-2", 8.2f, -9.6f, 0.6f, 0.6f)
        };

        public RoomSpotPlan[] Spots =
        {
            new(StationRooms.CryoPods, -6.4f, 9.67f),
            new(StationRooms.Airlock, 5.86f, 4.32f),
            new(StationRooms.Storage, 5.56f, -0.1f),
            new(GameIds.RoomMooring, -5.94f, -6.06f),
            new(GameIds.RoomWorkshop, -1.2f, 11.02f),
            new(GameIds.RoomComms, 0.81f, -5.36f),
            // On the way in, so the port opens before one has to walk round the sorter.
            new(GameIds.RoomPort, 2.68f, -3.23f),
            new(GameIds.RoomEngine, -11.83f, 1.28f)
        };

        [Tooltip("Pipes that leak while their space is broken.")]
        public SteamPlan[] Steam =
        {
            new(Hub, -1.45f, 6.65f, 2f),
            new(GameIds.RoomEngine, -10.7f, 3.57f, 3f)
        };

        public SpawnPlan[] Spawns =
        {
            new(StationSpawn.Bed, -6.4f, 8.9f, 1f, -1f),
            new(StationSpawn.Airlock, 5.5f, 4.1f, 1f, -1f),
            new(StationSpawn.Port, 2.5f, -3.45f, 1f, -1f)
        };

        [Tooltip("Of the solid at the feet of a person, u. The walker's middle stays this and its own radius away.")]
        public float ResidentRadius = 0.05f;

        public ResidentPlan[] Residents =
        {
            // In the bunk a step further from the bed than painted, so getting up offers the bed and not a talk.
            new("ingrid", "CHR_Ingrid_Station_Sheet", GameIds.MilestoneIngrid, GameIds.RoomWorkshop,
                new Vector2(-1.21f, 9.45f), new Vector2(-6.45f, 8.15f), "stationviews.npc.ingrid", true),
            // A step further from the door than she is painted, or the walker would not fit past her.
            new("linh", "CHR_Linh_Station_Sheet", GameIds.MilestoneLinh, GameIds.RoomComms,
                new Vector2(-0.7f, -6.35f), new Vector2(-4.6f, 8.55f), "stationviews.npc.linh", false)
        };
    }
}
