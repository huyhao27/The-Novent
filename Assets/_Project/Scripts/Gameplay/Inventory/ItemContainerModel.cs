using System;
using System.Collections.Generic;
using System.Linq;
using Novent.Gameplay.Shared.Inventory;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Plain C# item container measured in Khoi (GDD Player §3.0: stacked list by item type, no
    /// grid). Capacity &lt;= 0 means unlimited (shared storage). Additions are all-or-nothing.
    /// </summary>
    public sealed class ItemContainerModel : IReadOnlyItemContainer
    {
        private readonly IItemVolumeProvider _volumes;
        private readonly bool _allowZeroVolume;
        private readonly List<ItemStack> _items = new();
        private readonly Dictionary<string, int> _indexById = new(StringComparer.Ordinal);

        public ItemContainerModel(IItemVolumeProvider volumes, int capacity, bool allowZeroVolume = false)
        {
            _volumes = volumes ?? throw new ArgumentNullException(nameof(volumes));
            Capacity = capacity < 0 ? 0 : capacity;
            _allowZeroVolume = allowZeroVolume;
        }

        public IReadOnlyList<ItemStack> Items => _items;

        public int Capacity { get; private set; }

        public int UsedVolume { get; private set; }

        public event Action Changed;

        public int GetCount(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                return 0;
            }
            return _indexById.TryGetValue(itemId, out var index) ? _items[index].Amount : 0;
        }

        public bool Has(string itemId, int amount = 1)
        {
            if (amount <= 0)
            {
                return false;
            }
            return GetCount(itemId) >= amount;
        }

        /// <summary>True when adding amount of itemId would succeed without changing state.</summary>
        public bool CanAdd(string itemId, int amount)
        {
            return TryValidateAdd(itemId, amount, out _, out _, out _);
        }

        /// <summary>
        /// Adds amount of itemId, merging into an existing stack of the same itemId. Rejects the
        /// whole batch if the item is unknown, invalid for this container, or exceeds capacity.
        /// </summary>
        public bool TryAdd(string itemId, int amount, out int newAmount)
        {
            if (!TryValidateAdd(itemId, amount, out var existingIndex, out var nextAmount, out var nextVolume))
            {
                newAmount = GetCount(itemId);
                return false;
            }

            if (existingIndex >= 0)
            {
                _items[existingIndex] = new ItemStack(itemId, nextAmount);
            }
            else
            {
                _indexById[itemId] = _items.Count;
                _items.Add(new ItemStack(itemId, nextAmount));
            }

            UsedVolume = nextVolume;
            newAmount = nextAmount;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Removes amount of itemId; removes the stack when it reaches 0.</summary>
        public bool TryRemove(string itemId, int amount, out int newAmount)
        {
            if (string.IsNullOrWhiteSpace(itemId) || amount <= 0
                || !_indexById.TryGetValue(itemId, out var index))
            {
                newAmount = GetCount(itemId);
                return false;
            }

            var current = _items[index].Amount;
            if (current < amount)
            {
                newAmount = current;
                return false;
            }

            newAmount = current - amount;
            if (newAmount == 0)
            {
                RemoveStackAt(index);
            }
            else
            {
                _items[index] = new ItemStack(itemId, newAmount);
            }

            UsedVolume = ComputeVolume(_items);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Updates capacity in Khoi (0 or less = unlimited).</summary>
        public bool SetCapacity(int capacity)
        {
            var normalized = capacity < 0 ? 0 : capacity;
            if (Capacity == normalized)
            {
                return false;
            }
            Capacity = normalized;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Replaces stacks from a valid snapshot. Returns true only if state changed.</summary>
        public bool ReplaceSnapshot(IReadOnlyList<ItemStack> items, int capacity, bool notifyUnchanged = false)
        {
            if (!TryReplaceSnapshot(items, capacity, out var changed))
            {
                return false;
            }
            if (changed || notifyUnchanged)
            {
                NotifyChanged();
            }
            return changed;
        }

        internal void RestoreSavedContents(IReadOnlyList<ItemStack> items, int capacity)
        {
            // A local save may predate the current catalog or storage capacity.
            TryReplaceSnapshot(items, capacity, out _, validateContents: false);
            NotifyChanged();
        }

        internal void NotifyChanged()
        {
            Changed?.Invoke();
        }

        internal bool TryReplaceSnapshot(IReadOnlyList<ItemStack> items, int capacity, out bool changed,
            bool validateContents = true)
        {
            changed = false;
            var nextCapacity = Math.Max(0, capacity);
            var maxVolume = nextCapacity > 0 ? nextCapacity : int.MaxValue;
            long volume = 0;
            var nextItems = new List<ItemStack>(items?.Count ?? 0);
            var nextIndices = new Dictionary<string, int>(StringComparer.Ordinal);
            if (items != null)
            {
                for (var i = 0; i < items.Count; i++)
                {
                    var stack = items[i];
                    if (string.IsNullOrWhiteSpace(stack.ItemId) || stack.Amount <= 0)
                    {
                        if (validateContents)
                        {
                            return false;
                        }
                        continue;
                    }
                    if (validateContents)
                    {
                        if (!TryGetItemVolume(stack.ItemId, out var unitVolume))
                        {
                            return false;
                        }
                        volume += (long)unitVolume * stack.Amount;
                        if (volume > maxVolume)
                        {
                            return false;
                        }
                    }
                    if (nextIndices.TryGetValue(stack.ItemId, out var existingIndex))
                    {
                        var merged = (long)nextItems[existingIndex].Amount + stack.Amount;
                        if (validateContents && merged > int.MaxValue)
                        {
                            return false;
                        }
                        nextItems[existingIndex] = new ItemStack(stack.ItemId, (int)Math.Min(merged, int.MaxValue));
                    }
                    else
                    {
                        nextIndices[stack.ItemId] = nextItems.Count;
                        nextItems.Add(stack);
                    }
                }
            }

            var nextVolume = validateContents ? (int)volume : ComputeVolume(nextItems);
            if (Capacity == nextCapacity && UsedVolume == nextVolume && _items.SequenceEqual(nextItems))
            {
                return true;
            }

            _items.Clear();
            _items.AddRange(nextItems);
            _indexById.Clear();
            foreach (var pair in nextIndices)
            {
                _indexById.Add(pair.Key, pair.Value);
            }
            Capacity = nextCapacity;
            UsedVolume = nextVolume;
            changed = true;
            return true;
        }

        private bool TryGetItemVolume(string itemId, out int volume)
        {
            // Zero-volume items such as clues are reserved for storage (Docs/data-schema.md).
            return _volumes.TryGetVolume(itemId, out volume)
                && (volume > 0 || (_allowZeroVolume && volume == 0));
        }

        private bool TryValidateAdd(
            string itemId,
            int amount,
            out int existingIndex,
            out int nextAmount,
            out int nextVolume)
        {
            existingIndex = -1;
            nextAmount = 0;
            nextVolume = UsedVolume;

            if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
            {
                return false;
            }
            if (!TryGetItemVolume(itemId, out var unitVolume))
            {
                return false;
            }

            var addedVolume = (long)unitVolume * amount;
            var totalVolume = (long)UsedVolume + addedVolume;
            if (totalVolume > int.MaxValue)
            {
                return false;
            }
            if (Capacity > 0 && totalVolume > Capacity)
            {
                return false;
            }

            var currentAmount = 0;
            if (_indexById.TryGetValue(itemId, out existingIndex))
            {
                currentAmount = _items[existingIndex].Amount;
            }
            else
            {
                existingIndex = -1;
            }

            var totalAmount = (long)currentAmount + amount;
            if (totalAmount > int.MaxValue)
            {
                return false;
            }

            nextAmount = (int)totalAmount;
            nextVolume = (int)totalVolume;
            return true;
        }

        private void RemoveStackAt(int index)
        {
            _indexById.Remove(_items[index].ItemId);
            _items.RemoveAt(index);
            for (var i = index; i < _items.Count; i++)
            {
                _indexById[_items[i].ItemId] = i;
            }
        }

        private int ComputeVolume(IReadOnlyList<ItemStack> items)
        {
            long total = 0;
            for (var i = 0; i < items.Count; i++)
            {
                var stack = items[i];
                if (_volumes.TryGetVolume(stack.ItemId, out var unitVolume) && unitVolume > 0)
                {
                    total += (long)unitVolume * stack.Amount;
                    if (total >= int.MaxValue)
                    {
                        return int.MaxValue;
                    }
                }
            }
            return (int)total;
        }
    }
}
