using Novent.Gameplay.Shared.DayCycle;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Published on every machine.</summary>
    public readonly struct DayPhaseChangedEvent
    {
        public DayPhaseChangedEvent(int day, DayPhase phase)
        {
            Day = day;
            Phase = phase;
        }

        public int Day { get; }

        public DayPhase Phase { get; }
    }
}
