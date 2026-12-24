using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Equipment
{
    /// <summary>
    /// The crew's levels and the host's own loadout. Guests have no identity that outlives a session,
    /// so theirs starts from the default each time they join.
    /// </summary>
    [Serializable]
    public sealed class EquipmentSaveData
    {
        public const string Key = "equipment";

        public List<EquipmentLevel> Levels = new();
        public List<string> Loadout = new();
        public int Bottles;
    }
}
