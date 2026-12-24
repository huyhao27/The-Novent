namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>A paid service a ship asks for.</summary>
    public interface ITradeService
    {
        ServiceTiming Timing { get; }

        ServiceState State { get; }

        /// <summary>Work done, 0–1. Stays when the worker lets go.</summary>
        float Progress { get; }

        /// <summary>Seconds left on its own clock; runs only after the delivery.</summary>
        float Patience { get; }

        float PatienceMax { get; }
    }
}
