using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Shared station storage and suit bag capacity as saved with the world. Per-player trip bags
    /// are not persisted (GDD: loading a world resumes at the station with empty bags).
    /// Field names are the save format.
    /// </summary>
    [Serializable]
    public sealed class InventorySaveData
    {
        public const string Key = "inventory";

        public int bagCapacity = InventoryService.DefaultBagCapacity;
        public List<SavedItemStack> storageItems = new();
    }
}
