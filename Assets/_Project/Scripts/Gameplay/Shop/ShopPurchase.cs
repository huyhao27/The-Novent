using System;

namespace Novent.Gameplay.Shop
{
    /// <summary>How often one shop entry was bought.</summary>
    [Serializable]
    public struct ShopPurchase
    {
        public string EntryId;
        public int Today;
        public int Total;
    }
}
