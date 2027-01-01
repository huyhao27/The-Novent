using System;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>The one unit kept after a failed trip.</summary>
    [Serializable]
    public struct KeepItemRequest
    {
        public int TripIndex;
        public string ItemId;
        public string SpecimenId;
    }
}
