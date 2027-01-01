using System.Collections.Generic;

namespace Novent.Gameplay.Equipment
{
    /// <summary>One player's belt and bottles for the next trip. A tool is in one slot at most.</summary>
    internal sealed class PlayerKit
    {
        public const int SlotCount = 4;

        private readonly string[] _slots = new string[SlotCount];

        public PlayerKit(string fixedTool)
        {
            _slots[0] = fixedTool;
        }

        public Dictionary<string, int> Levels { get; } = new();

        public List<string> Selectable { get; } = new();

        public IReadOnlyList<string> Slots => _slots;

        public int ChosenBottles { get; set; }

        /// <summary>Bottles taken out of storage for the running trip; null in the station.</summary>
        public int? PackedBottles { get; set; }

        /// <summary>Puts a tool in a slot; when it was in another one, the two swap.</summary>
        public void Place(int slot, string toolId)
        {
            for (var i = 1; i < SlotCount && toolId != null; i++)
            {
                if (_slots[i] == toolId)
                {
                    _slots[i] = _slots[slot];
                }
            }
            _slots[slot] = toolId;
        }

        public void PlaceInFreeSlot(string toolId)
        {
            var free = -1;
            for (var i = SlotCount - 1; i > 0; i--)
            {
                if (_slots[i] == toolId)
                {
                    return;
                }
                if (_slots[i] == null)
                {
                    free = i;
                }
            }
            if (free > 0)
            {
                _slots[free] = toolId;
            }
        }
    }
}
