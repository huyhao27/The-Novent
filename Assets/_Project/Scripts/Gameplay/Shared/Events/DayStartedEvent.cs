namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Everyone slept and a new day began (Preparation phase). Published on every machine.</summary>
    public readonly struct DayStartedEvent
    {
        public DayStartedEvent(int day)
        {
            Day = day;
        }

        public int Day { get; }
    }
}
