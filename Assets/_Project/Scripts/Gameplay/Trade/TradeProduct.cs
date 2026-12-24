using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Trade
{
    /// <summary>One sellable key: a product, or one quality of a specimen product.</summary>
    public sealed class TradeProduct
    {
        public TradeProduct(string key, string productId, int star, int price, float seconds, int waste,
            string speciesId, IReadOnlyList<ItemAmount> inputs)
        {
            Key = key;
            ProductId = productId;
            Star = star;
            Price = price;
            Seconds = seconds;
            Waste = waste;
            SpeciesId = speciesId;
            Inputs = inputs;
            var name = new TextRef("product." + productId);
            Name = star < 0 ? name
                : star == 0 ? new TextRef("trade.product.dead", name)
                : new TextRef("trade.product.stars", name, star);
        }

        public string Key { get; }

        public string ProductId { get; }

        /// <summary>-1 without quality, 0 dead, 1–3 live stars.</summary>
        public int Star { get; }

        public int Price { get; }

        public float Seconds { get; }

        public int Waste { get; }

        /// <summary>Null unless a portion is made from one specimen.</summary>
        public string SpeciesId { get; }

        public IReadOnlyList<ItemAmount> Inputs { get; }

        public TextRef Name { get; }
    }
}
