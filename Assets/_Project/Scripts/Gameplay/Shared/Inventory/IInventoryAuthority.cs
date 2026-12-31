using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Host-only mutation door for gameplay modules (mining, crafting, trade, station repair, dev
    /// cheats). Every TryAdd/TryRemove call validates host authority and returns false on clients
    /// or when rejected. Get it with Services.Get&lt;IInventoryAuthority&gt;().
    /// </summary>
    public interface IInventoryAuthority : IInventory
    {
        /// <summary>Host only. Adds amount of itemId to player's bag; false on clients or if rejected.</summary>
        bool TryAddToBag(PlayerId player, string itemId, int amount);

        /// <summary>Host only. Removes amount of itemId from player's bag; false on clients or if insufficient.</summary>
        bool TryRemoveFromBag(PlayerId player, string itemId, int amount);

        /// <summary>Host only. Adds amount of itemId to shared storage; false on clients or if rejected.</summary>
        bool TryAddToStorage(string itemId, int amount);

        /// <summary>Host only. Removes amount of itemId from shared storage; false on clients or if insufficient.</summary>
        bool TryRemoveFromStorage(string itemId, int amount);
    }
}
