using System.Collections.Generic;

namespace Novent.Gameplay.Inventory
{
    /// <summary>
    /// Lookup for valid belt tool ids and starter tools. Implemented by InventoryConfig at
    /// runtime and ToolCatalogTable in EditMode tests.
    /// </summary>
    public interface IToolCatalogProvider
    {
        bool IsValidTool(string toolId);

        IReadOnlyList<string> StarterToolIds { get; }
    }
}
