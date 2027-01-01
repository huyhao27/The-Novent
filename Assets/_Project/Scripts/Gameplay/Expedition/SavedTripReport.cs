using System;
using Novent.Gameplay.Shared.Expedition;

namespace Novent.Gameplay.Expedition
{
    [Serializable]
    public sealed class SavedTripReport
    {
        public string Profile;
        public TripResult Result;
        public bool IsSettled;
    }
}
