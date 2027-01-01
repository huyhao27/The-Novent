using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Expedition;

namespace Novent.Gameplay.Expedition
{
    [Serializable]
    public sealed class ExpeditionSaveData
    {
        public const string Key = "expedition";

        public int TripIndex;

        public List<SavedOxygen> Oxygen;

        public List<string> FlyingProfiles;

        public List<SavedCrewMember> Crew;

        public ulong[] SuffocatedPlayers;
        public List<SavedTripReport> Reports;
        public float ChoiceSecondsRemaining;
        public bool HasChoiceDeadline;

        /// <summary>Saved while the crew was out. Loading such a world counts the trip as lost.</summary>
        public bool IsTripRunning;

        /// <summary>Outcome None = no report.</summary>
        public TripResult LastResult = new();
    }
}
