namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A ship let go of its dock, whether or not it was served.</summary>
    public readonly struct TradeShipLeftEvent
    {
        public TradeShipLeftEvent(int dock)
        {
            Dock = dock;
        }

        public int Dock { get; }
    }
}
