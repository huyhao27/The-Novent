using Novent.Gameplay.Shared.Hazards;

namespace Novent.Gameplay.Hazards
{
    /// <summary>State of a hazard at one step.</summary>
    public readonly struct HazardMoment
    {
        public HazardMoment(HazardPhase phase, int cycle, float phaseProgress, float travelled)
        {
            Phase = phase;
            Cycle = cycle;
            PhaseProgress = phaseProgress;
            Travelled = travelled;
        }

        public HazardPhase Phase { get; }

        /// <summary>Which activation or pass this is, counted from the start of the trip.</summary>
        public int Cycle { get; }

        /// <summary>0–1.</summary>
        public float PhaseProgress { get; }

        /// <summary>u from Start; 0 for a hazard that stays in place.</summary>
        public float Travelled { get; }
    }
}
