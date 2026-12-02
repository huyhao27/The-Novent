using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// Host-only mutation door for tool belt state (suit rack upgrades, station equipping, active slot changes).
    /// Every mutation validates host authority and returns false on clients or when rejected.
    /// Get it with Services.Get&lt;IToolBeltAuthority&gt;().
    /// </summary>
    public interface IToolBeltAuthority : IToolBelt
    {
        /// <summary>Host only. Equips toolId into slotIndex for player (swaps/moves if already equipped).</summary>
        bool TryEquipTool(PlayerId player, int slotIndex, string toolId);

        /// <summary>Host only. Clears tool from slotIndex for player.</summary>
        bool TryUnequipTool(PlayerId player, int slotIndex);

        /// <summary>Host only. Selects slotIndex as the active tool belt slot for player.</summary>
        bool TrySelectSlot(PlayerId player, int slotIndex);

        /// <summary>Host only. Updates shared suit tool belt slot count across all players.</summary>
        bool SetSlotCount(int slotCount);
    }
}
