using System;

namespace Novent.Gameplay.Equipment
{
    /// <summary>One owned tool or upgraded suit part in the save.</summary>
    [Serializable]
    public struct EquipmentLevel
    {
        public string TargetId;
        public int Level;
    }
}
