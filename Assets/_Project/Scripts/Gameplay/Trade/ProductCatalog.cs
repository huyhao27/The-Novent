using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.Trade
{
    /// <summary>Every product key of the tables, in table order.</summary>
    public sealed class ProductCatalog
    {
        private const int MaxStar = 3;

        private readonly List<TradeProduct> _all = new();
        private readonly Dictionary<string, TradeProduct> _byKey = new();

        public ProductCatalog(IContentDatabase content, int defaultWaste)
        {
            var rows = content.Rows("TradeProduct");
            foreach (var definition in content.TradeProducts.All)
            {
                var recipe = content.Recipes.Get(definition.RecipeId);
                var species = SpeciesOf(recipe.Inputs);
                var waste = defaultWaste;
                for (var i = 0; i < rows.Count; i++)
                {
                    if (rows[i].Id == definition.Id)
                    {
                        waste = rows[i].Int("WasteGenerated", defaultWaste);
                    }
                }
                for (var star = species == null ? -1 : 0; star <= (species == null ? -1 : MaxStar); star++)
                {
                    var key = star < 0 ? definition.Id : definition.Id + ":" + star;
                    var price = star < 0 ? definition.BasePrice : definition.StarPrice(star);
                    var product = new TradeProduct(key, definition.Id, star, price, definition.ProductionSeconds,
                        waste, species, recipe.Inputs);
                    _all.Add(product);
                    _byKey.Add(key, product);
                }
            }
        }

        public IReadOnlyList<TradeProduct> All => _all;

        public bool TryGet(string key, out TradeProduct product)
        {
            product = null;
            return key != null && _byKey.TryGetValue(key, out product);
        }

        public TradeProduct Get(string key)
        {
            if (!TryGet(key, out var product))
            {
                throw new InvalidOperationException($"TradeProduct.csv has no product key '{key}'.");
            }
            return product;
        }

        private static string SpeciesOf(IReadOnlyList<ItemAmount> inputs)
        {
            for (var i = 0; i < inputs.Count; i++)
            {
                if (inputs[i].ItemId.StartsWith(GameIds.SpeciesPrefix, StringComparison.Ordinal))
                {
                    return inputs[i].ItemId;
                }
            }
            return null;
        }
    }
}
