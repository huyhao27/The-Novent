using System;

namespace Novent.Gameplay.Shared.DayCycle
{
    [Serializable]
    public struct SkipPhaseRequest
    {
        public int Day;
        public DayPhase Phase;
    }
}
