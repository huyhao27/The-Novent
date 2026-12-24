namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Published on every machine.</summary>
    public readonly struct RoomRepairedEvent
    {
        public RoomRepairedEvent(string roomId)
        {
            RoomId = roomId;
        }

        public string RoomId { get; }
    }
}
