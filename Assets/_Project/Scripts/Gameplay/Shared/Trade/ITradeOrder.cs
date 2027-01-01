namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>One product a docked ship is waiting for.</summary>
    public interface ITradeOrder
    {
        int Id { get; }

        int Dock { get; }

        string ProductKey { get; }

        /// <summary>Seconds left.</summary>
        float Patience { get; }

        float PatienceMax { get; }

        float DisplayPatience => Patience;
    }
}
