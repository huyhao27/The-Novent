using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Read-only access to per-player tool belts without referencing the Inventory module.
    /// Get it with Services.Get&lt;IToolBelt&gt;(). Send EquipToolRequest / UnequipToolRequest /
    /// SelectToolSlotRequest on IRequestChannel to mutate state.
    /// </summary>
    public interface IToolBelt
    {
        /// <summary>Current shared suit rack slot count applied to all players' belts.</summary>
        int SlotCount { get; }

        /// <summary>Read-only view of the local player's tool belt, or null before a belt exists.</summary>
        IReadOnlyToolBelt LocalBelt { get; }

        /// <summary>Gets a read-only view of a player's tool belt; false if that player has no belt.</summary>
        bool TryGetBelt(PlayerId player, out IReadOnlyToolBelt belt);
    }
}
