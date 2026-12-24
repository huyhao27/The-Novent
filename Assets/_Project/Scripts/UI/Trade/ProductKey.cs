using System.Globalization;
using Novent.Gameplay.Shared.Content;

namespace Novent.UI.Trade
{
    /// <summary>Reads "product" and "product:stars" keys.</summary>
    public static class ProductKey
    {
        public static string IdOf(string key)
        {
            var colon = key.IndexOf(':');
            return colon < 0 ? key : key.Substring(0, colon);
        }

        /// <summary>-1 without a quality, 0 = dead, 1–3 = live stars.</summary>
        public static int StarOf(string key)
        {
            var colon = key.IndexOf(':');
            return colon < 0 ? -1 : int.Parse(key.Substring(colon + 1), CultureInfo.InvariantCulture);
        }

        public static int PriceOf(IContentDatabase content, string key)
        {
            var product = content.TradeProducts.Get(IdOf(key));
            var star = StarOf(key);
            return star < 0 ? product.BasePrice : product.StarPrice(star);
        }
    }
}
