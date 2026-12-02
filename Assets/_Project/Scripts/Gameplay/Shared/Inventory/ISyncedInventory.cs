using System.Collections.Generic;
using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// The netcode adapter's door into inventory: on clients it pushes the host's synced bag and
    /// storage state here. Gameplay code reads IInventory instead.
    /// </summary>
    public interface ISyncedInventory : IInventory
    {
        /// <summary>Live change to a player's bag from the host; announces BagChangedEvent and Changed.</summary>
        void ApplySyncedBag(PlayerId player, IReadOnlyList<ItemStack> items, int capacity, int usedVolume);

        /// <summary>Snapshot of a player's bag on join or load; announces BagChangedEvent with Delta == 0 and Changed.</summary>
        void RestoreBag(PlayerId player, IReadOnlyList<ItemStack> items, int capacity, int usedVolume);

        /// <summary>Live change to shared storage from the host; announces StorageChangedEvent and Changed.</summary>
        void ApplySyncedStorage(IReadOnlyList<ItemStack> items, int capacity, int usedVolume);

        /// <summary>Snapshot of shared storage on join or load; announces StorageChangedEvent with Delta == 0 and Changed.</summary>
        void RestoreStorage(IReadOnlyList<ItemStack> items, int capacity, int usedVolume);
    }
}
