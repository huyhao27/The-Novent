namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The trading hour closed and its report is settled. Published on every machine.</summary>
    public readonly struct TradeEndedEvent
    {
        public TradeEndedEvent(int tally, int reputation, bool isOrderDelivered)
        {
            Tally = tally;
            Reputation = reputation;
            IsOrderDelivered = isOrderDelivered;
        }

        public int Tally { get; }

        public int Reputation { get; }

        public bool IsOrderDelivered { get; }
    }
}
