using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Name the faulty module of the ship at a dock.</summary>
    [Serializable]
    public struct PickModuleRequest
    {
        public int Dock;

        /// <summary>1-based, as on the keys.</summary>
        public int Module;
    }
}
