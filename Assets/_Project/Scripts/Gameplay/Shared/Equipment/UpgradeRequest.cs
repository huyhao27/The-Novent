using System;

namespace Novent.Gameplay.Shared.Equipment
{
    [Serializable]
    public struct UpgradeRequest
    {
        public string UpgradeId;
        public bool CanRefineMissing;
    }
}
