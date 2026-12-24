namespace Novent.Gameplay.TradeViews
{
    /// <summary>What the sign over the fabricator says.</summary>
    public enum FabricatorState
    {
        Idle = 0,
        Working = 1,
        /// <summary>Slower, but still running.</summary>
        Hot = 2,
        Overheated = 3,
        WasteFull = 4,
        CounterFull = 5
    }
}
