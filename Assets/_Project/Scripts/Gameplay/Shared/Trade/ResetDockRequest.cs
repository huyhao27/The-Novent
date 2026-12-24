using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>The sender finished holding at a jammed dock clamp.</summary>
    [Serializable]
    public struct ResetDockRequest
    {
        public int Dock;
    }
}
