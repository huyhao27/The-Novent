using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>The sender finished holding at one leak of the hull at a dock.</summary>
    [Serializable]
    public struct SealLeakRequest
    {
        public int Dock;
        public int Leak;
    }
}
