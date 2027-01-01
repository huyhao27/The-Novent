using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Equipment
{
    [Serializable]
    public sealed class PlayerKitSaveData
    {
        public string Profile;
        public ulong Player;
        public List<EquipmentLevel> Levels = new();
        public List<string> Loadout = new();
        public int Bottles;
        public int PackedBottles = -1;
    }
}
