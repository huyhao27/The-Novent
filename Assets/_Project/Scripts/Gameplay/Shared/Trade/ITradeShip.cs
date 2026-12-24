namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>A visiting ship, at a dock or queued outside.</summary>
    public interface ITradeShip
    {
        /// <summary>Unique within the session.</summary>
        int Id { get; }

        /// <summary>Trader profile, e.g. TA01.</summary>
        string TypeId { get; }

        ShipState State { get; }

        /// <summary>Seconds left of docking, undocking or the tutorial ship's stay; 0 otherwise.</summary>
        float TimeLeft { get; }

        /// <summary>Null unless Waiting.</summary>
        ITradeOrder Order { get; }

        /// <summary>Null when the ship asked for nothing.</summary>
        ITradeService Service { get; }
    }
}
