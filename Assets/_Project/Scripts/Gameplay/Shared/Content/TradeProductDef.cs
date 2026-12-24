namespace Novent.Gameplay.Shared.Content
{
    /// <summary>TradeProduct.csv. Specimen products are priced by star, others have one price.</summary>
    public sealed class TradeProductDef
    {
        private readonly int[] _starPrices;

        public TradeProductDef(ITableRow row)
        {
            Id = row.Id;
            RecipeId = row.Text("RecipeID");
            Name = row.Text("NameKey");
            BasePrice = row.Int("PriceBase");
            _starPrices = new[] { row.Int("PriceDead"), row.Int("PriceStar1"), row.Int("PriceStar2"), row.Int("PriceStar3") };
            ProductionSeconds = row.Float("ProductionDuration");
        }

        public string Id { get; }

        public string RecipeId { get; }

        public string Name { get; }

        public int BasePrice { get; }

        public float ProductionSeconds { get; }

        /// <param name="star">0 = dead specimen, 1–3 = live stars.</param>
        public int StarPrice(int star)
        {
            return _starPrices[star];
        }
    }
}
