using System;

namespace Novent.Gameplay.Shared.Expedition
{
    [Serializable]
    public struct ShareOxygenRequest
    {
        public int TripIndex;
        public ulong Recipient;
        public bool IsHeld;
    }
}
