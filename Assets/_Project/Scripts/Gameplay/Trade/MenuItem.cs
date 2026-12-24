using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed class MenuItem : ITradeMenuItem
    {
        public MenuItem(TradeProduct product, int limit)
        {
            Product = product;
            Limit = limit;
        }

        public TradeProduct Product { get; }

        public string ProductKey => Product.Key;

        public int Limit { get; }

        public int Sold { get; set; }

        public int Reserved { get; set; }

        public int Remaining => Limit - Sold - Reserved;
    }
}
