using System;
using Novent.Gameplay.Shared.Expedition;

namespace Novent.Gameplay.Expedition
{
    [Serializable]
    public sealed class SavedCrewMember
    {
        public string Profile;
        public float Oxygen;
        public float SuffocationSeconds;
        public float ProtectionSeconds;
        public bool HasReturned;
        public bool HasFailed;
        public bool HasSuffocated;
        public TripResult Cargo;
    }
}
