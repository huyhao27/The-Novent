using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Equipment
{
    /// <summary>Shared levels and the host's kit use the legacy fields. Guest kits are keyed by profile.</summary>
    [Serializable]
    public sealed class EquipmentSaveData
    {
        public const string Key = "equipment";

        public List<EquipmentLevel> Levels = new();
        public List<string> Loadout = new();
        public int Bottles;
        public List<PlayerKitSaveData> GuestKits = new();
    }
}
