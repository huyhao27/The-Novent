namespace Novent.Gameplay.Shared.Events
{
    /// <summary>A finished product was picked up from a counter slot.</summary>
    public readonly struct TradeProductTakenEvent
    {
        public TradeProductTakenEvent(int slot)
        {
            Slot = slot;
        }

        public int Slot { get; }
    }
}
