namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// The local player pressed E at a room's spot; the UI opens the panel of that room. Published on
    /// this machine only.
    /// </summary>
    public readonly struct RoomOpenedEvent
    {
        public RoomOpenedEvent(string roomId)
        {
            RoomId = roomId;
        }

        /// <summary>A StationRooms or GameIds room id.</summary>
        public string RoomId { get; }
    }
}
