using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Shop
{
    [Serializable]
    public sealed class ShopSaveData
    {
        public const string Key = "shop";

        public List<ShopPurchase> Purchases = new();
    }
}
