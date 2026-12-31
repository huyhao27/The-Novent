using System;
using UnityEngine;

namespace Novent.Gameplay.Inventory
{
    /// <summary>Config entry mapping one GDD tool id to its display name.</summary>
    [Serializable]
    public struct ToolEntry
    {
        [SerializeField] private string _toolId;
        [SerializeField] private string _displayName;

        public ToolEntry(string toolId, string displayName = "")
        {
            _toolId = toolId;
            _displayName = displayName ?? string.Empty;
        }

        public string ToolId => _toolId;

        public string DisplayName => _displayName;
    }
}
