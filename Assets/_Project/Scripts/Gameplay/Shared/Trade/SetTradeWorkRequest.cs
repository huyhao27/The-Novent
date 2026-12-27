using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>The sender started or stopped a hold the rules follow step by step.</summary>
    [Serializable]
    public struct SetTradeWorkRequest
    {
        public TradeWork Work;
        public int Dock;
        public bool IsActive;

        /// <summary>Stopped by walking off instead of letting go: a charge is lost, but it is no mistake.</summary>
        public bool HasLeft;
    }
}
