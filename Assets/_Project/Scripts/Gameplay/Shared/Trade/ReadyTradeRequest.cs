using System;

namespace Novent.Gameplay.Shared.Trade
{
    [Serializable]
    public struct ReadyTradeRequest
    {
        public int Day;
        public int Revision;
        public bool IsReady;
    }
}
