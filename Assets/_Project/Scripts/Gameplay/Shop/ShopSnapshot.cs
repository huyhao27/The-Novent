using System;

namespace Novent.Gameplay.Shop
{
    [Serializable]
    public sealed class ShopSnapshot
    {
        public ShopSaveData Stock;
        public bool HasExpandedOffers;
    }
}
