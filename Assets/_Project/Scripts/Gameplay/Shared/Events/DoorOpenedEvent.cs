namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A Cinder door opened. Published on every machine.</summary>
    public readonly struct DoorOpenedEvent
    {
        public DoorOpenedEvent(string doorId)
        {
            DoorId = doorId;
        }

        public string DoorId { get; }
    }
}
