namespace Novent.Gameplay.Shared.DayCycle
{
    /// <summary>
    /// The netcode adapter's door into the day cycle: on clients it pushes the host's values here.
    /// Gameplay code reads IDayCycle instead.
    /// </summary>
    public interface ISyncedDayCycle : IDayCycle
    {
        void ApplySynced(int day, DayPhase phase, int tripsTaken, bool isTripActive);
    }
}
