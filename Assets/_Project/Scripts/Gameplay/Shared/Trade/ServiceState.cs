namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Life of a paid service; only Accepted can fail.</summary>
    public enum ServiceState
    {
        Offered = 0,
        Accepted = 1,
        Done = 2,
        Declined = 3
    }
}
