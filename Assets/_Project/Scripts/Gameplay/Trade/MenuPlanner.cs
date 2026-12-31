using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    /// <summary>What can go on the menu and what it costs. Reads storage, never changes it.</summary>
    public sealed class MenuPlanner
    {
        private readonly ProductCatalog _catalog;
        private readonly TradeBalance _balance;
        private readonly IStorage _storage;

        public MenuPlanner(ProductCatalog catalog, TradeBalance balance, IStorage storage)
        {
            _catalog = catalog;
            _balance = balance;
            _storage = storage;
        }

        /// <summary>What can still be filled once the other lines of <paramref name="menu"/> took theirs.</summary>
        public IReadOnlyList<ProductOffer> Offers(IReadOnlyList<MenuLine> menu = null)
        {
            var lines = Normalize(menu);
            lines.RemoveAll(l => !_catalog.TryGet(l.ProductKey, out _));
            var offers = new List<ProductOffer>();
            var others = new List<MenuLine>();
            var materials = new List<ItemAmount>();
            var specimenIds = new List<string>();
            foreach (var product in _catalog.All)
            {
                others.Clear();
                others.AddRange(lines);
                others.RemoveAll(l => l.ProductKey == product.Key);
                materials.Clear();
                specimenIds.Clear();
                Consume(others, new List<ItemAmount>(), materials, specimenIds, new List<ItemAmount>());
                var max = _storage.Count(product.Key) + Craftable(product, materials, specimenIds);
                if (max > 0 || others.Count < lines.Count)
                {
                    offers.Add(new ProductOffer(product.Key, product.ProductId, product.Star, product.Name,
                        product.Price, product.Seconds, max));
                }
            }
            return offers;
        }

        /// <summary>
        /// Portions of the temporary port's product that leave <paramref name="reserved"/> of its material
        /// untouched, for the next task the chapter needs (G85).
        /// </summary>
        public int SpareTemporaryPortions(IReadOnlyList<ItemAmount> reserved)
        {
            var input = _catalog.Get(_balance.TutorialProduct).Inputs[0];
            var held = 0;
            for (var i = 0; reserved != null && i < reserved.Count; i++)
            {
                if (reserved[i].ItemId == input.ItemId)
                {
                    held = reserved[i].Quantity;
                }
            }
            var spare = (_storage.Count(input.ItemId) - held) / input.Quantity;
            return Math.Max(0, Math.Min(_balance.TemporaryMaxOrders, spare));
        }

        /// <summary>Lines with no quantity are ignored and repeated keys add up, in first-seen order.</summary>
        public static List<MenuLine> Normalize(IReadOnlyList<MenuLine> lines)
        {
            var result = new List<MenuLine>();
            for (var i = 0; lines != null && i < lines.Count; i++)
            {
                var line = lines[i];
                if (line.Quantity <= 0)
                {
                    continue;
                }
                var index = result.FindIndex(l => l.ProductKey == line.ProductKey);
                if (index < 0)
                {
                    result.Add(line);
                }
                else
                {
                    line.Quantity += result[index].Quantity;
                    result[index] = line;
                }
            }
            return result;
        }

        public MenuPlan Plan(IReadOnlyList<MenuLine> lines, TradeStage stage)
        {
            var menu = Normalize(lines);
            var verdict = CheckShape(menu, stage);
            if (!verdict.IsOk)
            {
                return Failed(verdict, new List<ItemAmount>());
            }

            var fromStock = new List<ItemAmount>();
            var materials = new List<ItemAmount>();
            var specimenIds = new List<string>();
            var missing = new List<ItemAmount>();
            Consume(menu, fromStock, materials, specimenIds, missing);

            // The trader brings what the tutorial order lacks (G51).
            if (missing.Count > 0 && stage != TradeStage.Tutorial)
            {
                return Failed(Verdict.No("trade.menu.missing"), missing);
            }
            return new MenuPlan(Verdict.Ok, fromStock, materials, specimenIds, missing);
        }

        private Verdict CheckShape(List<MenuLine> menu, TradeStage stage)
        {
            if (menu.Count == 0)
            {
                return Verdict.No("trade.menu.empty");
            }
            var families = new List<string>();
            foreach (var line in menu)
            {
                if (!_catalog.TryGet(line.ProductKey, out var product))
                {
                    return Verdict.No("trade.menu.unknown");
                }
                if (!families.Contains(product.ProductId))
                {
                    families.Add(product.ProductId);
                }
            }
            if (stage == TradeStage.Tutorial
                && (menu.Count != 1 || menu[0].ProductKey != _balance.TutorialProduct || menu[0].Quantity != 1))
            {
                return Verdict.No("trade.menu.tutorial", _catalog.Get(_balance.TutorialProduct).Name);
            }
            if (stage == TradeStage.Temporary)
            {
                var portions = 0;
                foreach (var line in menu)
                {
                    if (line.ProductKey != _balance.TutorialProduct)
                    {
                        return Verdict.No("trade.menu.portBroken");
                    }
                    portions += line.Quantity;
                }
                if (portions > _balance.TemporaryMaxOrders)
                {
                    return Verdict.No("trade.menu.tooManyPortions", _balance.TemporaryMaxOrders);
                }
            }
            return families.Count > _balance.MaxProductTypes
                ? Verdict.No("trade.menu.tooMany", _balance.MaxProductTypes)
                : Verdict.Ok;
        }

        // Stocked portions go first (G9); lines share materials, so what earlier ones took is gone (G11).
        private void Consume(List<MenuLine> menu, List<ItemAmount> fromStock, List<ItemAmount> materials,
            List<string> specimenIds, List<ItemAmount> missing)
        {
            foreach (var line in menu)
            {
                var product = _catalog.Get(line.ProductKey);
                var stocked = Math.Min(_storage.Count(product.Key), line.Quantity);
                Accumulate(fromStock, product.Key, stocked);
                var needed = line.Quantity - stocked;
                if (needed == 0)
                {
                    continue;
                }
                foreach (var input in product.Inputs)
                {
                    var wanted = input.Quantity * needed;
                    if (input.ItemId == product.SpeciesId)
                    {
                        var found = TakeSpecimens(product, wanted, specimenIds);
                        Accumulate(missing, product.Key, wanted - found);
                        continue;
                    }
                    var left = _storage.Count(input.ItemId) - QuantityOf(materials, input.ItemId);
                    var take = Math.Min(left, wanted);
                    Accumulate(materials, input.ItemId, take);
                    Accumulate(missing, input.ItemId, wanted - take);
                }
            }
        }

        private int Craftable(TradeProduct product, List<ItemAmount> materials, List<string> takenIds)
        {
            var portions = product.Inputs.Count == 0 ? 0 : int.MaxValue;
            foreach (var input in product.Inputs)
            {
                var count = 0;
                if (input.ItemId == product.SpeciesId)
                {
                    foreach (var specimen in _storage.Specimens)
                    {
                        count += Matches(specimen, product) && !takenIds.Contains(specimen.Id) ? 1 : 0;
                    }
                }
                else
                {
                    count = _storage.Count(input.ItemId) - QuantityOf(materials, input.ItemId);
                }
                portions = Math.Min(portions, count / input.Quantity);
            }
            return portions;
        }

        private int TakeSpecimens(TradeProduct product, int count, List<string> ids)
        {
            var found = 0;
            for (var i = 0; i < _storage.Specimens.Count && found < count; i++)
            {
                var specimen = _storage.Specimens[i];
                if (Matches(specimen, product) && !ids.Contains(specimen.Id))
                {
                    ids.Add(specimen.Id);
                    found++;
                }
            }
            return found;
        }

        private static bool Matches(Specimen specimen, TradeProduct product)
        {
            return specimen.SpeciesId == product.SpeciesId
                && (product.Star == 0 ? !specimen.IsLive : specimen.IsLive && specimen.Stars == product.Star);
        }

        private static MenuPlan Failed(Verdict verdict, List<ItemAmount> missing)
        {
            return new MenuPlan(verdict, Array.Empty<ItemAmount>(), Array.Empty<ItemAmount>(), Array.Empty<string>(), missing);
        }

        private static int QuantityOf(List<ItemAmount> items, string id)
        {
            var index = items.FindIndex(a => a.ItemId == id);
            return index < 0 ? 0 : items[index].Quantity;
        }

        private static void Accumulate(List<ItemAmount> items, string id, int quantity)
        {
            if (quantity <= 0)
            {
                return;
            }
            var index = items.FindIndex(a => a.ItemId == id);
            if (index < 0)
            {
                items.Add(new ItemAmount(id, quantity));
            }
            else
            {
                items[index] = new ItemAmount(id, items[index].Quantity + quantity);
            }
        }
    }
}
