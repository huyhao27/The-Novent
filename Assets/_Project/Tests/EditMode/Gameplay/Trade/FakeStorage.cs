using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Tests.Gameplay.Trade
{
    internal sealed class FakeStorage : IStorageAuthority
    {
        private readonly Dictionary<string, int> _items = new();
        private readonly List<Specimen> _specimens = new();

        public int Tally { get; private set; }

        public IReadOnlyDictionary<string, int> Items => _items;

        public IReadOnlyList<Specimen> Specimens => _specimens;

        public int Count(string itemId) => _items.TryGetValue(itemId, out var count) ? count : 0;

        public void Add(string itemId, int quantity) => _items[itemId] = Count(itemId) + quantity;

        public bool TryTake(IReadOnlyList<ItemAmount> items, int tally = 0)
        {
            if (tally < 0 || Tally < tally)
            {
                return false;
            }
            foreach (var item in items)
            {
                if (Count(item.ItemId) < item.Quantity)
                {
                    return false;
                }
            }
            foreach (var item in items)
            {
                _items[item.ItemId] = Count(item.ItemId) - item.Quantity;
            }
            Tally -= tally;
            return true;
        }

        public bool TryExchange(IReadOnlyList<ItemAmount> items, int tally, ItemAmount output = default,
            IReadOnlyList<Specimen> specimens = null, Action commit = null)
        {
            if (specimens != null)
            {
                foreach (var specimen in specimens)
                {
                    if (!_specimens.Exists(stored => stored.Id == specimen.Id))
                    {
                        return false;
                    }
                }
            }
            if (!TryTake(items, tally))
            {
                return false;
            }
            if (specimens != null)
            {
                foreach (var specimen in specimens)
                {
                    TryTakeSpecimen(specimen.Id, out _);
                }
            }
            if (output.Quantity > 0)
            {
                Add(output.ItemId, output.Quantity);
            }
            commit?.Invoke();
            return true;
        }

        public void AddSpecimen(Specimen specimen) => _specimens.Add(specimen);

        public bool TryTakeSpecimen(string specimenId, out Specimen specimen)
        {
            var index = _specimens.FindIndex(s => s.Id == specimenId);
            specimen = index < 0 ? default : _specimens[index];
            if (index >= 0)
            {
                _specimens.RemoveAt(index);
            }
            return index >= 0;
        }

        public void AddTally(int amount) => Tally += amount;

        public bool TrySpendTally(int amount)
        {
            if (Tally < amount)
            {
                return false;
            }
            Tally -= amount;
            return true;
        }
    }
}
