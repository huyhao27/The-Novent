using System;

namespace Novent.Gameplay.Inventory
{
    /// <summary>JsonUtility-serializable item stack used inside InventorySaveData.</summary>
    [Serializable]
    public sealed class SavedItemStack
    {
        public string itemId;
        public int amount;
    }
}
