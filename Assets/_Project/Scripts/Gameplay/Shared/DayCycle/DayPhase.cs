namespace Novent.Gameplay.Shared.DayCycle
{
    /// <summary>GDD II.1.2: the five phases of a day, in order. Saved and synced as int: append only.</summary>
    public enum DayPhase
    {
        Preparation = 0,
        Trip1 = 1,
        Trip2 = 2,
        Trade = 3,
        EndOfDay = 4
    }
}
