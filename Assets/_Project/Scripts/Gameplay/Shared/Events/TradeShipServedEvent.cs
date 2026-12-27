namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A ship got the product it ordered.</summary>
    public readonly struct TradeShipServedEvent
    {
        public TradeShipServedEvent(int dock, float patienceShare)
        {
            Dock = dock;
            PatienceShare = patienceShare;
        }

        public int Dock { get; }

        /// <summary>0–1 of its patience was left.</summary>
        public float PatienceShare { get; }
    }
}
