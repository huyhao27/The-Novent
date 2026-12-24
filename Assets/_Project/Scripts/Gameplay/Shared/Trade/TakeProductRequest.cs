using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Pick a finished product off the counter into the sender's empty hands.</summary>
    [Serializable]
    public struct TakeProductRequest
    {
        public int CounterSlot;
    }
}
