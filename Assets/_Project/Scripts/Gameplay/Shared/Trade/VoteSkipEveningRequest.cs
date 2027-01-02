using System;

namespace Novent.Gameplay.Shared.Trade
{
    [Serializable]
    public struct VoteSkipEveningRequest
    {
        public int Day;
        public int Revision;
        public bool IsYes;
        public bool IsSleep;
    }
}
