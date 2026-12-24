using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Accept the service a docked ship is offering.</summary>
    [Serializable]
    public struct AcceptServiceRequest
    {
        public int Dock;
    }
}
