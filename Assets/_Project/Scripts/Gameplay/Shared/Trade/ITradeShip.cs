namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>A visiting ship, at a dock or queued outside.</summary>
    public interface ITradeShip
    {
        /// <summary>Unique within the session.</summary>
        int Id { get; }

        /// <summary>Trader profile, e.g. TA01.</summary>
        string TypeId { get; }

        /// <summary>Web profession ID for the selected TA02 variant, or null without one.</summary>
        string ProfessionId => null;

        /// <summary>True once the requested product was delivered, including during departure.</summary>
        bool IsRepaired => false;

        /// <summary>The product it came for, known from the start of docking; null without one.</summary>
        string ProductId => null;

        ShipState State { get; }

        /// <summary>Seconds left of docking, undocking or the stay after delivery; 0 otherwise.</summary>
        float TimeLeft { get; }

        /// <summary>Null unless Waiting.</summary>
        ITradeOrder Order { get; }

        /// <summary>Null when the ship asked for nothing.</summary>
        ITradeService Service { get; }
    }
}
