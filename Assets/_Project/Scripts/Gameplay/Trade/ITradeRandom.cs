namespace Novent.Gameplay.Trade
{
    /// <summary>The session's random stream: arrivals, orders, patience and services draw from it in order.</summary>
    public interface ITradeRandom
    {
        /// <summary>In [0, 1).</summary>
        double Value();
    }
}
