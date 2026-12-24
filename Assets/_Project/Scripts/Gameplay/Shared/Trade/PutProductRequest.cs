using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Put the carried product back on a free counter slot.</summary>
    [Serializable]
    public struct PutProductRequest
    {
        public int CounterSlot;
    }
}
