using System;
using Novent.Gameplay.Shared.DayCycle;

namespace Novent.Gameplay.DayCycle
{
    [Serializable]
    public sealed class DayCycleSaveData
    {
        public const string Key = "day-cycle";

        public int Day = 1;
        public DayPhase Phase;
    }
}
