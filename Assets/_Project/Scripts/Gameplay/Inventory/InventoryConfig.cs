using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Tuning data for the Inventory module: default bag capacity (GDD Player/Upgrade: 80 Khoi at
    /// tier 0) and temporary item-to-Khoi table until ContentDatabase imports items.json.
    /// Read-only at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Novent/Config/Inventory", fileName = "InventoryConfig")]
    public sealed class InventoryConfig : ScriptableObject, IItemVolumeProvider
    {
        [Tooltip("Default per-player bag capacity in Khoi at suit tier 0 (GDD Upgrade: 80, 100, 126, 168, 216).")]
        [SerializeField, Min(1)] private int _defaultBagCapacity = InventoryService.DefaultBagCapacity;

        [Tooltip("Shared station storage capacity in Khoi; 0 means unlimited.")]
        [SerializeField, Min(0)] private int _storageCapacity;

        [SerializeField] private List<ItemVolumeEntry> _items = new();

        private Dictionary<string, int> _lookup;

        public int DefaultBagCapacity => _defaultBagCapacity;

        public int StorageCapacity => _storageCapacity;

        public IReadOnlyList<ItemVolumeEntry> Items => _items;

        public bool TryGetVolume(string itemId, out int volume)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                volume = 0;
                return false;
            }
            EnsureLookup();
            return _lookup.TryGetValue(itemId, out volume);
        }

        private void OnEnable()
        {
            RebuildLookup();
        }

        private void OnValidate()
        {
            if (_defaultBagCapacity < 1)
            {
                _defaultBagCapacity = InventoryService.DefaultBagCapacity;
            }
            if (_storageCapacity < 0)
            {
                _storageCapacity = 0;
            }
            RebuildLookup();
        }

        private void Reset()
        {
            _defaultBagCapacity = InventoryService.DefaultBagCapacity;
            _storageCapacity = 0;
            _items = new List<ItemVolumeEntry>(ItemVolumeTable.CreateDefaultEntries());
            RebuildLookup();
        }

        private void EnsureLookup()
        {
            if (_lookup == null)
            {
                RebuildLookup();
            }
        }

        private void RebuildLookup()
        {
            _lookup = new Dictionary<string, int>(StringComparer.Ordinal);
            if (_items == null)
            {
                return;
            }
            foreach (var entry in _items)
            {
                if (string.IsNullOrWhiteSpace(entry.ItemId) || entry.Volume < 0)
                {
                    continue;
                }
                if (_lookup.ContainsKey(entry.ItemId))
                {
                    Debug.LogWarning($"InventoryConfig: duplicate itemId '{entry.ItemId}'; keeping first entry.", this);
                    continue;
                }
                _lookup[entry.ItemId] = entry.Volume;
            }
        }
    }
}
