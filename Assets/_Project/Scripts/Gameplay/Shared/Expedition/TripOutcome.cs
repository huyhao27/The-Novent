namespace Novent.Gameplay.Shared.Expedition
{
    public enum TripOutcome
    {
        None = 0,
        Returned = 1,

        /// <summary>Out of Oxy: one unit is kept, the rest is lost.</summary>
        OutOfOxygen = 2,

        /// <summary>Quit mid-trip: everything is lost, the phase is spent.</summary>
        Abandoned = 3
    }
}
