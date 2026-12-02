using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Plain C# tool catalog lookup used by EditMode tests and as a fallback when no config asset
    /// is assigned. Default entries match GDD v0.5 ITEM LIST MVP belt tools.
    /// </summary>
    public sealed class ToolCatalogTable : IToolCatalogProvider
    {
        private readonly HashSet<string> _validToolIds = new(StringComparer.Ordinal);
        private readonly List<ToolEntry> _entries = new();
        private readonly List<string> _starterToolIds = new();

        public ToolCatalogTable(IEnumerable<ToolEntry> entries, IEnumerable<string> starterToolIds = null)
        {
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    if (string.IsNullOrWhiteSpace(entry.ToolId) || !_validToolIds.Add(entry.ToolId))
                    {
                        continue;
                    }
                    _entries.Add(entry);
                }
            }

            if (starterToolIds != null)
            {
                foreach (var toolId in starterToolIds)
                {
                    if (string.IsNullOrWhiteSpace(toolId) || !_validToolIds.Contains(toolId))
                    {
                        continue;
                    }
                    if (!_starterToolIds.Contains(toolId))
                    {
                        _starterToolIds.Add(toolId);
                    }
                }
            }
        }

        public IReadOnlyList<ToolEntry> Entries => _entries;

        public IReadOnlyList<string> StarterToolIds => _starterToolIds;

        public bool IsValidTool(string toolId)
        {
            return !string.IsNullOrWhiteSpace(toolId) && _validToolIds.Contains(toolId);
        }

        /// <summary>MVP belt tools from GDD v0.5 ITEM LIST (excluding keys and sample cage).</summary>
        public static ToolEntry[] CreateDefaultEntries()
        {
            return new[]
            {
                new ToolEntry("TOL-101", "Mining Tool"),
                new ToolEntry("TOL-102", "Harpoon"),
                new ToolEntry("TOL-103", "Stun Baton"),
                new ToolEntry("TOL-104", "Net Gun")
            };
        }

        /// <summary>GDD Player §3.0: starter belt equips Mining Tool (slot 0) and Harpoon (slot 1).</summary>
        public static string[] CreateDefaultStarterToolIds()
        {
            return new[] { "TOL-101", "TOL-102" };
        }

        public static ToolCatalogTable CreateDefault()
        {
            return new ToolCatalogTable(CreateDefaultEntries(), CreateDefaultStarterToolIds());
        }
    }
}
