using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>A product the menu can list.</summary>
    public readonly struct ProductOffer
    {
        public ProductOffer(string productKey, string productId, int star, TextRef name, int price, float seconds, int max)
        {
            ProductKey = productKey;
            ProductId = productId;
            Star = star;
            Name = name;
            Price = price;
            Seconds = seconds;
            Max = max;
        }

        public string ProductKey { get; }

        public string ProductId { get; }

        /// <summary>-1 for products without quality, 0 = dead specimen, 1–3 = live stars.</summary>
        public int Star { get; }

        public TextRef Name { get; }

        public int Price { get; }

        /// <summary>Fabrication time of one portion.</summary>
        public float Seconds { get; }

        /// <summary>Portions available from products in stock plus materials, for this product alone.</summary>
        public int Max { get; }
    }
}
