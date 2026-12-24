namespace Novent.Gameplay.StationViews
{
    public enum RoomState
    {
        Working = 0,

        /// <summary>Broken, materials missing.</summary>
        Broken = 1,

        /// <summary>Broken, everything for the repair is there.</summary>
        Repairable = 2,

        /// <summary>Broken, and somebody has to be rescued or something done first.</summary>
        Locked = 3
    }
}
