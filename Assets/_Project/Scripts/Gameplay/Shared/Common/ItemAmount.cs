using System;

namespace Novent.Gameplay.Shared.Common
{
    /// <summary>An item id and how many units of it.</summary>
    [Serializable]
    public struct ItemAmount
    {
        public string ItemId;
        public int Quantity;

        public ItemAmount(string itemId, int quantity)
        {
            ItemId = itemId;
            Quantity = quantity;
        }
    }
}
