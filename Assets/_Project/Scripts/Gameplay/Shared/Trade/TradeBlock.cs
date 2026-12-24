namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Why the fabricator stands still.</summary>
    [System.Flags]
    public enum TradeBlock
    {
        None = 0,
        CounterFull = 1,
        WasteFull = 2,
        Overheated = 4
    }
}
