using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>A paid service a ship asks for.</summary>
    public interface ITradeService
    {
        ServiceKind Kind { get; }

        ServiceTiming Timing { get; }

        ServiceState State { get; }

        /// <summary>The crew has not finished one of this kind yet, so it is worth explaining.</summary>
        bool IsNew { get; }

        /// <summary>0–1. Recharge: the charge. Hull: share of the leaks sealed. Diagnosis: always 0.</summary>
        float Progress { get; }

        /// <summary>For a moment after a mistake nothing can be done.</summary>
        bool IsPaused { get; }

        /// <summary>Recharge: the charge must be let go between these two, 0–1.</summary>
        float ZoneStart { get; }

        float ZoneEnd { get; }

        /// <summary>Hull: along the edge of the dock. Empty for the other kinds.</summary>
        IReadOnlyList<ITradeLeak> Leaks { get; }

        /// <summary>Diagnosis: the module with the odd signal, 1-based.</summary>
        int FaultyModule { get; }

        /// <summary>Diagnosis: the last sound module that was picked, 0 = none.</summary>
        int WrongModule { get; }

        /// <summary>Seconds left on its own clock; runs only after the delivery.</summary>
        float Patience { get; }

        float PatienceMax { get; }

        float DisplayPatience => Patience;
    }
}
