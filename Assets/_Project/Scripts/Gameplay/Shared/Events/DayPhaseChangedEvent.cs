using Novent.Gameplay.Shared.DayCycle;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The day moved to another phase, or a trip started or ended within it. Published on every machine.</summary>
    public readonly struct DayPhaseChangedEvent
    {
        public DayPhaseChangedEvent(int day, DayPhase phase, bool isTripActive)
        {
            Day = day;
            Phase = phase;
            IsTripActive = isTripActive;
        }

        public int Day { get; }

        public DayPhase Phase { get; }

        public bool IsTripActive { get; }
    }
}
