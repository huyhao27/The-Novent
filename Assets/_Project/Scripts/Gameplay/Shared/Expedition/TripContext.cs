using Novent.Gameplay.Shared.DayCycle;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>What a trip starts with.</summary>
    public sealed class TripContext
    {
        public TripContext(int tripIndex, uint seed, DayPhase phase, int departureCrewCount = 1)
        {
            TripIndex = tripIndex;
            Seed = seed;
            Phase = phase;
            DepartureCrewCount = departureCrewCount;
        }

        /// <summary>1-based across the whole save.</summary>
        public int TripIndex { get; }

        public uint Seed { get; }

        public DayPhase Phase { get; }
        public int DepartureCrewCount { get; }

        public bool IsNight => Phase == DayPhase.Evening;
    }
}
