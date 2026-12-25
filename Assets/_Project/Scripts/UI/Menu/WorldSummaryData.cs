using System;
using Novent.Gameplay.Shared.DayCycle;

namespace Novent.UI.Menu
{
    /// <summary>What the main menu tells about a world without opening it. Saved inside that world.</summary>
    [Serializable]
    public sealed class WorldSummaryData
    {
        /// <summary>0 = the world was last saved before summaries existed.</summary>
        public int day;
        public DayPhase phase;
        public int chapter = 1;

        /// <summary>Saved during a trip: opening the world costs that trip.</summary>
        public bool isTripRunning;
    }
}
