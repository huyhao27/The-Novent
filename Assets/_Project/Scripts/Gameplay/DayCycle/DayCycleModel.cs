using System;
using Novent.Gameplay.Shared.DayCycle;

namespace Novent.Gameplay.DayCycle
{
    /// <summary>
    /// The day's rules (GDD II.1.2–II.1.3), with no Unity or network types: phases in a fixed order,
    /// at most two trips, trading after the trips, a new day only by sleeping. Each Try… returns false
    /// and changes nothing when the rule forbids the step.
    /// </summary>
    public sealed class DayCycleModel
    {
        /// <summary>GDD II.1.3: "Tối đa 2 chuyến mỗi ngày".</summary>
        public const int MaxTripsPerDay = 2;

        /// <remarks>Out-of-range values (a hand-edited or damaged save) fall back to the start of the day.</remarks>
        public DayCycleModel(int day = 1, DayPhase phase = DayPhase.Preparation, int tripsTaken = 0)
        {
            Day = day < 1 ? 1 : day;
            Phase = Enum.IsDefined(typeof(DayPhase), phase) ? phase : DayPhase.Preparation;
            TripsTaken = Math.Clamp(tripsTaken, 0, MaxTripsPerDay);
        }

        public int Day { get; private set; }

        public DayPhase Phase { get; private set; }

        public int TripsTaken { get; private set; }

        public bool IsTripActive { get; private set; }

        public bool CanStartTrip =>
            !IsTripActive && TripsTaken < MaxTripsPerDay && Phase is DayPhase.Preparation or DayPhase.Trip1;

        /// <summary>The airlock opened: Preparation → Trip 1, or Trip 1 (back home) → Trip 2.</summary>
        public bool TryStartTrip()
        {
            if (!CanStartTrip)
            {
                return false;
            }
            TripsTaken++;
            Phase = TripsTaken == 1 ? DayPhase.Trip1 : DayPhase.Trip2;
            IsTripActive = true;
            return true;
        }

        /// <summary>Everyone is back. After the second trip only trading is left, so it opens on its own.</summary>
        public bool TryEndTrip()
        {
            if (!IsTripActive)
            {
                return false;
            }
            IsTripActive = false;
            if (TripsTaken >= MaxTripsPerDay)
            {
                Phase = DayPhase.Trade;
            }
            return true;
        }

        /// <summary>Opens trading early from Preparation or between trips, giving up the trips left.</summary>
        public bool TryOpenTrade()
        {
            if (IsTripActive || Phase is not (DayPhase.Preparation or DayPhase.Trip1 or DayPhase.Trip2))
            {
                return false;
            }
            Phase = DayPhase.Trade;
            return true;
        }

        public bool TryEndTrade()
        {
            if (Phase != DayPhase.Trade)
            {
                return false;
            }
            Phase = DayPhase.EndOfDay;
            return true;
        }

        /// <summary>The sleep chamber: only at End of Day (GDD: that phase cannot be skipped).</summary>
        public bool TrySleep()
        {
            if (Phase != DayPhase.EndOfDay)
            {
                return false;
            }
            Day++;
            Phase = DayPhase.Preparation;
            TripsTaken = 0;
            return true;
        }
    }
}
