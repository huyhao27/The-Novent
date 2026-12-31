using System;

namespace Novent.Gameplay.DayCycle
{
    /// <summary>The day as saved with the world. Field names are the save format.</summary>
    [Serializable]
    public sealed class DayCycleSaveData
    {
        public const string Key = "daycycle";

        public int day = 1;
        public int phase;
        public int tripsTaken;
    }
}
