using System;
using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Tuning data for the Inventory module: default bag capacity (GDD Player/Upgrade: 80 Khoi at
    /// tier 0), default tool belt slot count (3 at tier 0), and temporary item/tool tables until
    /// ContentDatabase imports JSON data. Read-only at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Novent/Config/Inventory", fileName = "InventoryConfig")]
    public sealed class InventoryConfig : ScriptableObject, IItemVolumeProvider, IToolCatalogProvider
    {
        private static readonly string[] s_defaultStarterTools = ToolCatalogTable.CreateDefaultStarterToolIds();

        [Tooltip("Default per-player bag capacity in Khoi at suit tier 0 (GDD Upgrade: 80, 100, 126, 168, 216).")]
        [SerializeField, Min(1)] private int _defaultBagCapacity = InventoryService.DefaultBagCapacity;

        [Tooltip("Shared station storage capacity in Khoi; 0 means unlimited.")]
        [SerializeField, Min(0)] private int _storageCapacity;

        [SerializeField] private List<ItemVolumeEntry> _items = new();

        [Tooltip("Default tool belt slot count at suit tier 0 (GDD RACK tiers 0..2: 3, 4, 5).")]
        [SerializeField, Min(1)] private int _defaultToolBeltSlots = ToolBeltService.DefaultSlotCount;

        [SerializeField] private List<ToolEntry> _tools = new();

        [Tooltip("Tool ids pre-equipped into slots 0..N-1 for a fresh belt.")]
        [SerializeField] private List<string> _starterTools = new();

        private Dictionary<string, int> _lookup;
        private HashSet<string> _toolLookup;

        public int DefaultBagCapacity => _defaultBagCapacity;

        public int StorageCapacity => _storageCapacity;

        public IReadOnlyList<ItemVolumeEntry> Items => _items;

        public int DefaultToolBeltSlots => _defaultToolBeltSlots > 0 ? _defaultToolBeltSlots : ToolBeltService.DefaultSlotCount;

        public IReadOnlyList<ToolEntry> Tools => _tools;

        public IReadOnlyList<string> StarterToolIds =>
            (_tools == null || _tools.Count == 0) && (_starterTools == null || _starterTools.Count == 0)
                ? s_defaultStarterTools
                : _starterTools;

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

        public bool IsValidTool(string toolId)
        {
            if (string.IsNullOrWhiteSpace(toolId))
            {
                return false;
            }
            EnsureLookup();
            return _toolLookup.Contains(toolId);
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
            if (_defaultToolBeltSlots < 1)
            {
                _defaultToolBeltSlots = ToolBeltService.DefaultSlotCount;
            }
            RebuildLookup();
        }

        private void Reset()
        {
            _defaultBagCapacity = InventoryService.DefaultBagCapacity;
            _storageCapacity = 0;
            _items = new List<ItemVolumeEntry>(ItemVolumeTable.CreateDefaultEntries());
            _defaultToolBeltSlots = ToolBeltService.DefaultSlotCount;
            _tools = new List<ToolEntry>(ToolCatalogTable.CreateDefaultEntries());
            _starterTools = new List<string>(ToolCatalogTable.CreateDefaultStarterToolIds());
            RebuildLookup();
        }

        private void EnsureLookup()
        {
            if (_lookup == null || _toolLookup == null)
            {
                RebuildLookup();
            }
        }

        private void RebuildLookup()
        {
            _lookup = new Dictionary<string, int>(StringComparer.Ordinal);
            if (_items != null)
            {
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

            _toolLookup = new HashSet<string>(StringComparer.Ordinal);
            if (_tools == null || _tools.Count == 0)
            {
                foreach (var entry in ToolCatalogTable.CreateDefaultEntries())
                {
                    _toolLookup.Add(entry.ToolId);
                }
                return;
            }

            foreach (var entry in _tools)
            {
                if (string.IsNullOrWhiteSpace(entry.ToolId))
                {
                    continue;
                }
                if (!_toolLookup.Add(entry.ToolId))
                {
                    Debug.LogWarning($"InventoryConfig: duplicate toolId '{entry.ToolId}'; keeping first entry.", this);
                }
            }
        }
    }
}
