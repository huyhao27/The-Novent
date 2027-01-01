using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Hand the carried product to the ship at a dock.</summary>
    [Serializable]
    public struct DeliverProductRequest
    {
        public int Dock;
        public int OrderId;
    }
}
