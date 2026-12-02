using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Plain C# item volume lookup used by EditMode tests and as a fallback when no config asset
    /// is assigned. Default entries match GDD v0.5 ITEM LIST and Docs/data-schema.md MVP items.
    /// </summary>
    public sealed class ItemVolumeTable : IItemVolumeProvider
    {
        private readonly Dictionary<string, int> _volumes = new(StringComparer.Ordinal);
        private readonly List<ItemVolumeEntry> _entries = new();

        public ItemVolumeTable(IEnumerable<ItemVolumeEntry> entries)
        {
            if (entries == null)
            {
                return;
            }
            foreach (var entry in entries)
            {
                if (string.IsNullOrWhiteSpace(entry.ItemId) || entry.Volume < 0)
                {
                    continue;
                }
                if (_volumes.ContainsKey(entry.ItemId))
                {
                    continue;
                }
                _volumes[entry.ItemId] = entry.Volume;
                _entries.Add(entry);
            }
        }

        public IReadOnlyList<ItemVolumeEntry> Entries => _entries;

        public bool TryGetVolume(string itemId, out int volume)
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                volume = 0;
                return false;
            }
            return _volumes.TryGetValue(itemId, out volume);
        }

        /// <summary>MVP sample items from GDD v0.5 ITEM LIST and Docs/data-schema.md.</summary>
        public static ItemVolumeEntry[] CreateDefaultEntries()
        {
            return new[]
            {
                new ItemVolumeEntry("RES-101", 1, "Hull Shard"),
                new ItemVolumeEntry("RES-102", 1, "Frayed Cable"),
                new ItemVolumeEntry("RES-103", 2, "Meteoric Iron Ore"),
                new ItemVolumeEntry("RES-104", 1, "Scorched Circuit"),
                new ItemVolumeEntry("RES-105", 2, "Murky Ice"),
                new ItemVolumeEntry("RES-106", 1, "Earth Trinkets"),
                new ItemVolumeEntry("SMP-101", 1, "Outer Tissue"),
                new ItemVolumeEntry("CON-101", 2, "Spare Canister"),
                new ItemVolumeEntry("COM-101", 2, "Steel Plate"),
                new ItemVolumeEntry("CLU-101", 0, "Cradle Log (Clue)")
            };
        }

        public static ItemVolumeTable CreateDefault()
        {
            return new ItemVolumeTable(CreateDefaultEntries());
        }
    }
}
