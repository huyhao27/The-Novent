using System;
using Novent.Gameplay.Shared.Hazards;

namespace Novent.Gameplay.Hazards
{
    /// <summary>
    /// Phase and position as a pure function of the step number, so machines that agree on trip time
    /// agree on every hazard without syncing any of them.
    /// </summary>
    public static class HazardTimeline
    {
        private const double Tiny = 1e-9;

        public static HazardMoment At(HazardProfile profile, float pathLength, float phaseOffset, long step, double stepSeconds)
        {
            return profile.IsDrifting
                ? Drifting(profile, pathLength, phaseOffset, step, stepSeconds)
                : Timed(profile, phaseOffset, step, stepSeconds);
        }

        // Rest first, with the warning as its last part, then active. Whole steps, so phases never jitter.
        private static HazardMoment Timed(HazardProfile profile, float phaseOffset, long step, double stepSeconds)
        {
            var rest = Steps(profile.RestSeconds, stepSeconds);
            var active = Steps(profile.ActiveSeconds, stepSeconds);
            var warning = Math.Min(rest, Steps(profile.WarningSeconds, stepSeconds));
            var period = rest + active;
            var total = step + Steps(phaseOffset, stepSeconds);
            var cycle = (int)(total / period);
            var now = total % period;
            if (now >= rest)
            {
                return new HazardMoment(HazardPhase.Active, cycle, Ratio(now - rest, active), 0f);
            }
            var quiet = rest - warning;
            return now >= quiet
                ? new HazardMoment(HazardPhase.Warning, cycle, Ratio(now - quiet, warning), 0f)
                : new HazardMoment(HazardPhase.Resting, cycle, Ratio(now, quiet), 0f);
        }

        private static HazardMoment Drifting(
            HazardProfile profile, float pathLength, float phaseOffset, long step, double stepSeconds)
        {
            double rest = profile.RestSeconds;
            var travel = pathLength / (double)profile.MoveSpeed;
            var period = rest + travel;
            var time = step * stepSeconds + phaseOffset;
            var cycle = (int)Math.Floor((time + Tiny) / period);
            var now = Math.Max(0.0, time - cycle * period);
            if (now >= rest - Tiny)
            {
                var travelled = Math.Max(0.0, Math.Min(pathLength, (now - rest) * profile.MoveSpeed));
                return new HazardMoment(HazardPhase.Active, cycle, Ratio(travelled, pathLength), (float)travelled);
            }
            var quiet = Math.Max(0.0, rest - profile.WarningSeconds);
            return now >= quiet
                ? new HazardMoment(HazardPhase.Warning, cycle, Ratio(now - quiet, rest - quiet), 0f)
                : new HazardMoment(HazardPhase.Resting, cycle, Ratio(now, quiet), 0f);
        }

        /// <summary>Whole steps in a duration, halves up; the margin keeps float noise from losing a step.</summary>
        internal static long Steps(double seconds, double stepSeconds)
        {
            return (long)Math.Floor(seconds / stepSeconds + 0.5 + 1e-4);
        }

        private static float Ratio(double part, double whole)
        {
            return whole <= 0.0 ? 0f : (float)Math.Min(1.0, part / whole);
        }
    }
}
