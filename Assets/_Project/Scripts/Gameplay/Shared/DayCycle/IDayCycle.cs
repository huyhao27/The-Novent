using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.DayCycle
{
    /// <summary>The crew's day: two trips, an evening, sleep. Shared, saved, owned by the host.</summary>
    public interface IDayCycle
    {
        /// <summary>1-based.</summary>
        int Day { get; }

        DayPhase Phase { get; }

        Verdict CheckSkip();

        Verdict CheckSleep();
    }
}
