namespace Novent.Gameplay.Shared.DayCycle
{
    /// <summary>
    /// The netcode adapter's door into the day cycle: on clients it pushes the host's values here.
    /// Gameplay code reads IDayCycle instead.
    /// </summary>
    public interface ISyncedDayCycle : IDayCycle
    {
        /// <summary>A change the host just made; announces DayStartedEvent when the day moved forward.</summary>
        void ApplySynced(int day, DayPhase phase, int tripsTaken, bool isTripActive);

        /// <summary>A snapshot on join or load; announces the phase but never a new day.</summary>
        void Restore(int day, DayPhase phase, int tripsTaken, bool isTripActive);
    }
}
