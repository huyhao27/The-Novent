namespace Novent.Gameplay.Shared.DayCycle
{
    /// <summary>Host only.</summary>
    public interface IDayCycleAuthority : IDayCycle
    {
        /// <summary>A trip or a trade session used up the current phase.</summary>
        void CompletePhase();

        void CompleteSleep();

        /// <summary>Forces a phase (sync, dev tools).</summary>
        void Set(int day, DayPhase phase);
    }
}
