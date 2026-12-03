using System.Collections.Generic;
using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// The netcode adapter's door into inventory: on clients it pushes the host's synced bag and
    /// storage state here. Gameplay code reads IInventory instead.
    /// Used volume is derived from the stacks and the item catalog. The usedVolume parameter is
    /// retained for compatibility.
    /// Invalid snapshots leave the current state unchanged. Bags require a positive capacity.
    /// Storage supports capacity zero for unlimited volume.
    /// </summary>
    public interface ISyncedInventory : IInventory
    {
        /// <summary>Applies a live host snapshot. An unchanged bag produces no events.</summary>
        void ApplySyncedBag(PlayerId player, IReadOnlyList<ItemStack> items, int capacity, int usedVolume);

        /// <summary>Snapshot of a player's bag on join or load; announces BagChangedEvent with Delta == 0 and Changed.</summary>
        void RestoreBag(PlayerId player, IReadOnlyList<ItemStack> items, int capacity, int usedVolume);

        /// <summary>Applies a live host snapshot. Unchanged storage produces no events.</summary>
        void ApplySyncedStorage(IReadOnlyList<ItemStack> items, int capacity, int usedVolume);

        /// <summary>Snapshot of shared storage on join or load; announces StorageChangedEvent with Delta == 0 and Changed.</summary>
        void RestoreStorage(IReadOnlyList<ItemStack> items, int capacity, int usedVolume);
    }
}
