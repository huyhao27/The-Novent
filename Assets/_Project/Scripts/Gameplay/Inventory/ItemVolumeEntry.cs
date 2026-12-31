using System;
using UnityEngine;

namespace Novent.Gameplay.Inventory
{
    /// <summary>Config entry mapping one GDD item id to its volume in Khoi per unit.</summary>
    [Serializable]
    public struct ItemVolumeEntry
    {
        [SerializeField] private string _itemId;
        [Tooltip("Volume in Khoi occupied by one unit in a bag (0 = not carried in bag).")]
        [SerializeField, Min(0)] private int _volume;
        [SerializeField] private string _displayName;

        public ItemVolumeEntry(string itemId, int volume, string displayName = "")
        {
            _itemId = itemId;
            _volume = volume < 0 ? 0 : volume;
            _displayName = displayName ?? string.Empty;
        }

        public string ItemId => _itemId;

        public int Volume => _volume;

        public string DisplayName => _displayName;
    }
}
