namespace Novent.Gameplay.StationViews
{
    /// <summary>Events of VfxProfile.csv that happen in the station.</summary>
    public static class StationVfxEvents
    {
        /// <summary>A repaired machine starts up.</summary>
        public const string MachineOn = "machine:on";

        /// <summary>Light spreads over the floor of a repaired room; Scale is the size of the room.</summary>
        public const string RoomRepaired = "room:repaired";

        /// <summary>That light reaches a wall, drawn from corner to corner.</summary>
        public const string RoomWall = "room:wall";
    }
}
