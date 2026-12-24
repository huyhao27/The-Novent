using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>The sender started or stopped a hold whose progress stays when released.</summary>
    [Serializable]
    public struct SetTradeWorkRequest
    {
        public TradeWork Work;
        public int Dock;
        public bool IsActive;
    }
}
