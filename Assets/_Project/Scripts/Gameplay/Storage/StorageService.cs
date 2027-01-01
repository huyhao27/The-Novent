using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.Gameplay.Storage
{
    /// <summary>
    /// Everything the crew owns except tools: items, blueprints (never more than one of each),
    /// specimens and Tally. No limit, nothing expires.
    /// </summary>
    public sealed class StorageService : IStorageAuthority, IDisposable
    {
        // Goods removed by GD-183 and what they turn into, as web 164 (game/index.mjs, doiHangCu).
        // An animal comes back with this many grams, the middle of its species' range in CreatureStats.csv.
        private static readonly Dictionary<string, (string Id, int Amount)> s_oldGoods = new()
        {
            { "CGO-102", ("RES-102", 4) }, { "CGO-103", ("RES-103", 2) }, { "CGO-104", ("RES-105", 2) },
            { "CGO-109", ("RES-106", 1) }, { "CGO-113", ("COM-105", 1) },
            { "CGO-151", ("DL-G01", 1300) }, { "CGO-152", ("DL-G02", 1800) }, { "CGO-153", ("DL-G04", 1000) },
            { "CGO-154", ("DL-G05", 7500) }
        };

        private readonly IContentDatabase _content;
        private readonly Dictionary<string, int> _items = new();
        private readonly List<Specimen> _specimens = new();
        private readonly Dictionary<string, int> _needed = new();

        public StorageService(IContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            EventBus<DevCheatEvent>.Subscribe(HandleDevCheat);
        }

        public int Tally { get; private set; }

        public IReadOnlyDictionary<string, int> Items => _items;

        public IReadOnlyList<Specimen> Specimens => _specimens;

        public int Count(string itemId)
        {
            return itemId != null && _items.TryGetValue(itemId, out var count) ? count : 0;
        }

        public void Add(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId))
            {
                throw new ArgumentException("An item id is needed.", nameof(itemId));
            }
            if (quantity <= 0)
            {
                return;
            }
            // A blueprint is knowledge: a second copy teaches nothing.
            _items[itemId] = IsBlueprint(itemId) ? 1 : Count(itemId) + quantity;
            Announce();
        }

        public bool TryTake(IReadOnlyList<ItemAmount> items, int tally = 0)
        {
            return TryExchange(items, tally);
        }

        public bool TryExchange(IReadOnlyList<ItemAmount> items, int tally, ItemAmount output = default,
            IReadOnlyList<Specimen> specimens = null, Action commit = null)
        {
            if (tally < 0 || Tally < tally || output.Quantity < 0
                || (output.Quantity > 0 && string.IsNullOrEmpty(output.ItemId)))
            {
                return false;
            }
            // Summed first: the same id may be listed twice.
            _needed.Clear();
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Quantity < 0 || string.IsNullOrEmpty(items[i].ItemId))
                {
                    return false;
                }
                _needed.TryGetValue(items[i].ItemId, out var needed);
                if (items[i].Quantity > int.MaxValue - needed)
                {
                    return false;
                }
                _needed[items[i].ItemId] = needed + items[i].Quantity;
            }
            foreach (var pair in _needed)
            {
                if (Count(pair.Key) < pair.Value)
                {
                    return false;
                }
            }
            var outputCount = 0;
            if (output.Quantity > 0)
            {
                _needed.TryGetValue(output.ItemId, out var taken);
                var total = (long)Count(output.ItemId) - taken + output.Quantity;
                if (!IsBlueprint(output.ItemId) && total > int.MaxValue)
                {
                    return false;
                }
                outputCount = IsBlueprint(output.ItemId) ? 1 : (int)total;
            }
            var specimenIds = specimens == null ? null : new HashSet<string>();
            if (specimens != null)
            {
                foreach (var specimen in specimens)
                {
                    if (!specimenIds.Add(specimen.Id) || !_specimens.Exists(stored => stored.Id == specimen.Id))
                    {
                        return false;
                    }
                }
            }
            foreach (var pair in _needed)
            {
                var left = Count(pair.Key) - pair.Value;
                if (left > 0)
                {
                    _items[pair.Key] = left;
                }
                else
                {
                    _items.Remove(pair.Key);
                }
            }
            Tally -= tally;
            if (outputCount > 0)
            {
                _items[output.ItemId] = outputCount;
            }
            if (specimenIds != null)
            {
                _specimens.RemoveAll(specimen => specimenIds.Contains(specimen.Id));
            }
            var changed = _needed.Count > 0 || tally > 0 || outputCount > 0 || specimenIds?.Count > 0;
            commit?.Invoke();
            if (changed)
            {
                Announce();
            }
            return true;
        }

        public void AddSpecimen(Specimen specimen)
        {
            _specimens.Add(specimen);
            Announce();
        }

        public bool TryTakeSpecimen(string specimenId, out Specimen specimen)
        {
            for (var i = 0; i < _specimens.Count; i++)
            {
                if (_specimens[i].Id == specimenId)
                {
                    specimen = _specimens[i];
                    _specimens.RemoveAt(i);
                    Announce();
                    return true;
                }
            }
            specimen = default;
            return false;
        }

        public void AddTally(int amount)
        {
            if (amount <= 0)
            {
                return;
            }
            Tally += amount;
            Announce();
        }

        public bool TrySpendTally(int amount)
        {
            if (amount < 0 || Tally < amount)
            {
                return false;
            }
            Tally -= amount;
            Announce();
            return true;
        }

        public StorageSaveData Capture()
        {
            var data = new StorageSaveData { Tally = Tally };
            foreach (var pair in _items)
            {
                data.Items.Add(new ItemAmount(pair.Key, pair.Value));
            }
            data.Specimens.AddRange(_specimens);
            return data;
        }

        /// <param name="data">Null for a new world: empty storage, 0 Tally.</param>
        public void Restore(StorageSaveData data)
        {
            _items.Clear();
            _specimens.Clear();
            Tally = 0;
            if (data != null)
            {
                Tally = Math.Max(0, data.Tally);
                foreach (var item in data.Items)
                {
                    if (item.Quantity > 0)
                    {
                        _items[item.ItemId] = item.Quantity;
                    }
                }
                _specimens.AddRange(data.Specimens);
                ConvertOldGoods();
            }
            Announce();
        }

        public void Dispose()
        {
            EventBus<DevCheatEvent>.Unsubscribe(HandleDevCheat);
        }

        private static bool IsBlueprint(string itemId)
        {
            return itemId.StartsWith(GameIds.BlueprintPrefix, StringComparison.Ordinal);
        }

        // Stored goods are "CGO-102", or "CGO-151:2" for an animal of two stars (0 = dead).
        private void ConvertOldGoods()
        {
            var made = 0;
            foreach (var key in new List<string>(_items.Keys))
            {
                var parts = key.Split(':');
                if (!s_oldGoods.TryGetValue(parts[0], out var goods))
                {
                    continue;
                }
                var count = _items[key];
                _items.Remove(key);
                if (!goods.Id.StartsWith(GameIds.SpeciesPrefix, StringComparison.Ordinal))
                {
                    _items[goods.Id] = Count(goods.Id) + count * goods.Amount;
                    continue;
                }
                var stars = parts.Length > 1 && int.TryParse(parts[1], out var read) ? read : 0;
                for (var i = 0; i < count; i++)
                {
                    string id;
                    do
                    {
                        id = $"gd183-{++made}";
                    }
                    while (_specimens.Exists(specimen => specimen.Id == id));
                    _specimens.Add(new Specimen
                    {
                        Id = id, SpeciesId = goods.Id, WeightGrams = goods.Amount, IsLive = stars > 0, Stars = stars
                    });
                }
            }
        }

        private static void Announce()
        {
            EventBus<StorageChangedEvent>.Publish(new StorageChangedEvent());
        }

        private void HandleDevCheat(DevCheatEvent e)
        {
            if (e.Request.Cheat == DevCheat.AddTally)
            {
                AddTally(e.Request.Amount);
                return;
            }
            var itemId = e.Request.ItemId;
            if (e.Request.Cheat != DevCheat.AddItem || string.IsNullOrEmpty(itemId)
                || itemId.StartsWith(GameIds.ToolPrefix, StringComparison.Ordinal))
            {
                return;
            }
            // A mistyped id would stay in the save for good.
            if (!_content.Items.TryGet(itemId, out _) && !_content.TradeProducts.TryGet(itemId, out _) && !IsBlueprint(itemId))
            {
                Debug.LogWarning($"[DevTools] There is no item '{itemId}'.");
                return;
            }
            Add(itemId, e.Request.Amount);
        }
    }
}
