using System;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>The sender flew home (corridor or beacon), ran out of Oxy, or quit.</summary>
    [Serializable]
    public struct EndTripRequest
    {
        public TripOutcome Outcome;
    }
}
