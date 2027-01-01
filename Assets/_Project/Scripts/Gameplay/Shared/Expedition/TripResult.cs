using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>Trip report, saved until the next trip so the choice of what to keep survives a quit.</summary>
    [Serializable]
    public sealed class TripResult
    {
        public TripOutcome Outcome;

        /// <summary>Home from a recall beacon: there is no door to sink into, so no cut.</summary>
        public bool ByBeacon;
        public int TripIndex;
        public float Seconds;

        /// <summary>What was in Cargo when the trip ended.</summary>
        public List<ItemAmount> Items = new();
        public List<Specimen> Specimens = new();

        /// <summary>Someone was towed to the dock; that stays done even when the trip fails.</summary>
        public bool HasRescued;

        /// <summary>After running out of Oxy: true until the player picked the one unit to keep.</summary>
        public bool IsAwaitingChoice;
        public bool IsCrewReport;

        public string KeptItemId;
        public string KeptSpecimenId;
    }
}
