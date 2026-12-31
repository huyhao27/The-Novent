using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Read-only access to per-player bags and shared station storage without referencing the
    /// Inventory module. Get it with Services.Get&lt;IInventory&gt;(). UI and clients never write
    /// state through this interface (send TransferItemRequest on IRequestChannel instead);
    /// host-side gameplay modules mutate inventory via IInventoryAuthority.
    /// </summary>
    public interface IInventory
    {
        /// <summary>Read-only view of the shared station storage.</summary>
        IReadOnlyItemContainer Storage { get; }

        /// <summary>Read-only view of the local player's bag, or null before a bag exists.</summary>
        IReadOnlyItemContainer LocalBag { get; }

        /// <summary>Gets a read-only view of a player's bag; false if that player has no bag.</summary>
        bool TryGetBag(PlayerId player, out IReadOnlyItemContainer bag);
    }
}
