using System;
using System.Collections.Generic;
using System.Linq;
using Novent.Gameplay.Shared.Inventory;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Plain C# model for a player's tool belt (GDD Player §3.0: 3/4/5 slots for RACK tiers 0..2,
    /// each tool unique on the belt, empty slots allowed).
    /// </summary>
    public sealed class ToolBeltModel : IReadOnlyToolBelt
    {
        private readonly IToolCatalogProvider _catalog;
        private readonly List<string> _slots = new();

        public ToolBeltModel(
            IToolCatalogProvider catalog,
            int slotCount,
            IReadOnlyList<string> starterToolIds = null)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _slots.AddRange(CreateStarterSlots(_catalog, slotCount, starterToolIds));
            ActiveSlotIndex = 0;
        }

        internal static string[] CreateStarterSlots(
            IToolCatalogProvider catalog,
            int slotCount,
            IReadOnlyList<string> starterToolIds)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }
            var normalizedCount = slotCount < 1 ? 1 : slotCount;
            var slots = new string[normalizedCount];
            for (var i = 0; i < normalizedCount; i++)
            {
                slots[i] = string.Empty;
            }

            if (starterToolIds == null || starterToolIds.Count == 0)
            {
                return slots;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var nextSlot = 0;
            for (var i = 0; i < starterToolIds.Count && nextSlot < normalizedCount; i++)
            {
                var toolId = starterToolIds[i];
                if (string.IsNullOrWhiteSpace(toolId) || !catalog.IsValidTool(toolId) || !seen.Add(toolId))
                {
                    continue;
                }
                slots[nextSlot] = toolId;
                nextSlot++;
            }

            return slots;
        }

        public int SlotCount => _slots.Count;

        public IReadOnlyList<string> Slots => _slots;

        public int ActiveSlotIndex { get; private set; }

        public string ActiveToolId => _slots[ActiveSlotIndex];

        public event Action Changed;

        public string GetToolAt(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < _slots.Count ? _slots[slotIndex] : string.Empty;
        }

        public bool TryFindSlot(string toolId, out int slotIndex)
        {
            if (string.IsNullOrWhiteSpace(toolId))
            {
                slotIndex = -1;
                return false;
            }
            for (var i = 0; i < _slots.Count; i++)
            {
                if (string.Equals(_slots[i], toolId, StringComparison.Ordinal))
                {
                    slotIndex = i;
                    return true;
                }
            }
            slotIndex = -1;
            return false;
        }

        public bool HasTool(string toolId)
        {
            return TryFindSlot(toolId, out _);
        }

        /// <summary>
        /// Equips toolId into slotIndex. Swaps with the previous slot if toolId is already equipped
        /// elsewhere so each tool remains unique on the belt.
        /// </summary>
        public bool TryEquip(
            int slotIndex,
            string toolId,
            out bool activeToolChanged,
            out string previousActiveToolId)
        {
            previousActiveToolId = ActiveToolId;
            activeToolChanged = false;

            if (slotIndex < 0 || slotIndex >= _slots.Count
                || string.IsNullOrWhiteSpace(toolId) || !_catalog.IsValidTool(toolId)
                || string.Equals(_slots[slotIndex], toolId, StringComparison.Ordinal))
            {
                return false;
            }

            if (TryFindSlot(toolId, out var existingIndex))
            {
                _slots[existingIndex] = _slots[slotIndex];
                _slots[slotIndex] = toolId;
            }
            else
            {
                _slots[slotIndex] = toolId;
            }

            activeToolChanged = !string.Equals(previousActiveToolId, ActiveToolId, StringComparison.Ordinal);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Clears the tool at slotIndex back to empty.</summary>
        public bool TryUnequip(
            int slotIndex,
            out bool activeToolChanged,
            out string previousActiveToolId)
        {
            previousActiveToolId = ActiveToolId;
            activeToolChanged = false;

            if (slotIndex < 0 || slotIndex >= _slots.Count || string.IsNullOrEmpty(_slots[slotIndex]))
            {
                return false;
            }

            _slots[slotIndex] = string.Empty;
            activeToolChanged = slotIndex == ActiveSlotIndex;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Selects slotIndex as active (empty slots are valid and represent empty hands).</summary>
        public bool TrySelectSlot(
            int slotIndex,
            out int previousSlotIndex,
            out string previousToolId)
        {
            previousSlotIndex = ActiveSlotIndex;
            previousToolId = ActiveToolId;

            if (slotIndex < 0 || slotIndex >= _slots.Count || slotIndex == ActiveSlotIndex)
            {
                return false;
            }

            ActiveSlotIndex = slotIndex;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Updates slot count, appending empty slots or trimming trailing slots and clamping active index.</summary>
        public bool SetSlotCount(
            int slotCount,
            out bool activeChanged,
            out int previousSlotIndex,
            out string previousToolId)
        {
            previousSlotIndex = ActiveSlotIndex;
            previousToolId = ActiveToolId;
            activeChanged = false;

            if (slotCount < 1 || slotCount == _slots.Count)
            {
                return false;
            }

            if (slotCount > _slots.Count)
            {
                while (_slots.Count < slotCount)
                {
                    _slots.Add(string.Empty);
                }
            }
            else
            {
                _slots.RemoveRange(slotCount, _slots.Count - slotCount);
                if (ActiveSlotIndex >= slotCount)
                {
                    ActiveSlotIndex = slotCount - 1;
                    activeChanged = true;
                }
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Replaces all slots and active index from a host snapshot or saved state.</summary>
        public void ReplaceSnapshot(IReadOnlyList<string> slots, int activeSlotIndex, bool notifyUnchanged = false)
        {
            var nextSlots = new List<string>(Math.Max(1, slots?.Count ?? 0));
            if (slots == null || slots.Count == 0)
            {
                nextSlots.Add(string.Empty);
            }
            else
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                for (var i = 0; i < slots.Count; i++)
                {
                    var toolId = slots[i];
                    if (string.IsNullOrWhiteSpace(toolId) || !seen.Add(toolId))
                    {
                        nextSlots.Add(string.Empty);
                    }
                    else
                    {
                        nextSlots.Add(toolId);
                    }
                }
            }

            var nextIndex = Math.Clamp(activeSlotIndex, 0, nextSlots.Count - 1);
            if (ActiveSlotIndex == nextIndex && _slots.SequenceEqual(nextSlots))
            {
                if (notifyUnchanged)
                {
                    Changed?.Invoke();
                }
                return;
            }

            _slots.Clear();
            _slots.AddRange(nextSlots);
            ActiveSlotIndex = nextIndex;
            Changed?.Invoke();
        }
    }
}
