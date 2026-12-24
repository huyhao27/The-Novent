namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>One menu line during a session. Sold plus Reserved never exceeds Limit.</summary>
    public interface ITradeMenuItem
    {
        string ProductKey { get; }

        int Limit { get; }

        int Sold { get; }

        /// <summary>Held by open orders.</summary>
        int Reserved { get; }

        int Remaining { get; }
    }
}
