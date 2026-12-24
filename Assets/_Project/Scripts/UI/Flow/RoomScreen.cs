namespace Novent.UI.Flow
{
    /// <summary>What standing at a room's spot and pressing Interact leads to.</summary>
    public enum RoomScreen
    {
        /// <summary>Nothing to open; the message says why or what the room does.</summary>
        Message,
        Repair,
        Sleep,
        Airlock,
        Storage,
        Workshop,
        Shop,
        Evening
    }
}
