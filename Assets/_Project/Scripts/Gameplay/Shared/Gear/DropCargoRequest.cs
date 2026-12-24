using System;

namespace Novent.Gameplay.Shared.Gear
{
    /// <summary>Throw something out of the sender's Cargo.</summary>
    [Serializable]
    public struct DropCargoRequest
    {
        /// <summary>Item id, or empty when SpecimenId is set.</summary>
        public string ItemId;
        public int Quantity;
        public string SpecimenId;
    }
}
