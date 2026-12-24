using System;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>Turn down the service a docked ship is offering; costs nothing.</summary>
    [Serializable]
    public struct DeclineServiceRequest
    {
        public int Dock;
    }
}
