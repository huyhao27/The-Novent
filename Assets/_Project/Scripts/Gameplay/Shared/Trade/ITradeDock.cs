namespace Novent.Gameplay.Shared.Trade
{
    public interface ITradeDock
    {
        int Index { get; }

        /// <summary>The dock is still unrepaired.</summary>
        bool IsClosed { get; }

        /// <summary>Null when empty.</summary>
        ITradeShip Ship { get; }

        /// <summary>The clamp jammed; no ship can dock until someone resets it.</summary>
        bool NeedsReset { get; }
    }
}
