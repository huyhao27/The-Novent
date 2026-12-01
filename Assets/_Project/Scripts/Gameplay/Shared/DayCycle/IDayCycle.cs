namespace Novent.Gameplay.Shared.DayCycle
{
    /// <summary>
    /// Read-only view of the day: which day, which phase, whether a trip is out. The host changes it
    /// (trip events from other modules, SleepRequest / OpenTradeRequest from players); every change is
    /// announced with DayPhaseChangedEvent and DayStartedEvent. Get it with Services.Get&lt;IDayCycle&gt;().
    /// </summary>
    public interface IDayCycle
    {
        /// <summary>1 on a new world.</summary>
        int Day { get; }

        DayPhase Phase { get; }

        /// <summary>Trips started today, 0..MaxTripsPerDay.</summary>
        int TripsTaken { get; }

        /// <summary>True from the airlock opening until everyone is back or pulled back.</summary>
        bool IsTripActive { get; }

        /// <summary>The airlock is open for another trip now.</summary>
        bool CanStartTrip { get; }
    }
}
