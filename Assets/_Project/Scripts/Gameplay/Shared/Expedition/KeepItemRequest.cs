using System;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>The one unit kept after a failed trip.</summary>
    [Serializable]
    public struct KeepItemRequest
    {
        public string ItemId;
        public string SpecimenId;
    }
}
