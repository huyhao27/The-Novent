using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Read-only view of a bag or shared storage. Safe for UI and clients; mutations go through
    /// IInventoryAuthority on the host or TransferItemRequest on IRequestChannel.
    /// </summary>
    public interface IReadOnlyItemContainer
    {
        /// <summary>Current non-empty item stacks in this container.</summary>
        IReadOnlyList<ItemStack> Items { get; }

        /// <summary>Maximum volume in Khoi; 0 or less means unlimited (for example, shared storage).</summary>
        int Capacity { get; }

        /// <summary>Total volume currently occupied in Khoi.</summary>
        int UsedVolume { get; }

        /// <summary>Returns the current count of itemId, or 0 if absent.</summary>
        int GetCount(string itemId);

        /// <summary>True when the container holds at least amount of itemId.</summary>
        bool Has(string itemId, int amount = 1);

        /// <summary>Raised on this machine whenever the container's contents change or are restored.</summary>
        event Action Changed;
    }
}
