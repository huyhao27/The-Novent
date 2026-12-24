namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Where a ship is in its visit.</summary>
    public enum ShipState
    {
        Queued = 0,
        Docking = 1,
        Waiting = 2,
        Served = 3,
        Undocking = 4
    }
}
