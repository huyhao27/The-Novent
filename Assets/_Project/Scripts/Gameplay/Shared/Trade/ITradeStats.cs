namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Running totals. Tally and reputation are paid out when the session closes.</summary>
    public interface ITradeStats
    {
        int Goods { get; }

        int Tips { get; }

        int ServicePay { get; }

        /// <summary>Goods + Tips + ServicePay.</summary>
        int Tally { get; }

        int ReputationChange { get; }

        int OrdersTaken { get; }

        int OrdersDelivered { get; }

        /// <summary>Ships that gave up outside, or found the queue full.</summary>
        int ShipsLeft { get; }

        int ServicesAccepted { get; }

        int ServicesDone { get; }
    }
}
