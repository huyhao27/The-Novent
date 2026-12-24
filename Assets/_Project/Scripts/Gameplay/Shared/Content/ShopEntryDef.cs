namespace Novent.Gameplay.Shared.Content
{
    /// <summary>ShopEntry.csv.</summary>
    public sealed class ShopEntryDef
    {
        public ShopEntryDef(ITableRow row)
        {
            Id = row.Id;
            ItemId = row.Text("ItemID");
            Quantity = row.Int("PurchaseQuantity", 1);
            Price = row.Int("PriceAmount");
            DailyLimit = row.Int("DailyStockLimit");
            LifetimeLimit = row.Int("LifetimePurchaseLimit");
            NeedsFirstOrder = row.Text("StockMode") == "GuaranteedRequired";
        }

        public string Id { get; }

        public string ItemId { get; }

        public int Quantity { get; }

        public int Price { get; }

        /// <summary>0 = no daily limit.</summary>
        public int DailyLimit { get; }

        /// <summary>0 = no lifetime limit.</summary>
        public int LifetimeLimit { get; }

        /// <summary>Progression items appear after the tutorial order (C1.8).</summary>
        public bool NeedsFirstOrder { get; }
    }
}
