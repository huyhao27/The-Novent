namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The local player walked into another room of the station, or left the station.</summary>
    public readonly struct StationRoomEnteredEvent
    {
        public StationRoomEnteredEvent(string roomId)
        {
            RoomId = roomId;
        }

        /// <summary>Null outside every room.</summary>
        public string RoomId { get; }
    }
}
