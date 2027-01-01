using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Equipment
{
    [Serializable]
    public sealed class EquipmentSnapshot
    {
        public List<EquipmentLevel> SharedLevels = new();
        public List<PlayerKitSaveData> Kits = new();
        public bool CanBuyTools;
    }
}
