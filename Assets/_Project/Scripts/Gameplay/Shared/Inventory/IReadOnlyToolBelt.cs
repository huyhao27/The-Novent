using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Read-only view of a player's tool belt. Empty slots hold <see cref="string.Empty"/>.
    /// Safe for UI and clients; mutations go through IToolBeltAuthority on the host or requests on IRequestChannel.
    /// </summary>
    public interface IReadOnlyToolBelt
    {
        /// <summary>Total number of slots in this belt.</summary>
        int SlotCount { get; }

        /// <summary>Ordered slot contents; empty slots are string.Empty.</summary>
        IReadOnlyList<string> Slots { get; }

        /// <summary>Zero-based index of the currently selected slot.</summary>
        int ActiveSlotIndex { get; }

        /// <summary>Tool id in the active slot, or string.Empty when the active slot is empty.</summary>
        string ActiveToolId { get; }

        /// <summary>Returns the tool id at slotIndex, or string.Empty when empty or out of range.</summary>
        string GetToolAt(int slotIndex);

        /// <summary>Finds the zero-based slot holding toolId; false if not equipped.</summary>
        bool TryFindSlot(string toolId, out int slotIndex);

        /// <summary>True when toolId is equipped in any slot.</summary>
        bool HasTool(string toolId);

        /// <summary>Raised on this machine whenever the belt's slots, active slot, or slot count change or restore.</summary>
        event Action Changed;
    }
}
