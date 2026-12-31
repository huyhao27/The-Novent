using System;

namespace Novent.Gameplay.Shared.Expedition
{
    [Serializable]
    public struct PumpOxygenRequest
    {
        public bool IsPumping;
        public bool DepartWhenFull;
    }
}
