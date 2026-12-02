using System.Collections.Generic;
using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>
    /// The netcode adapter's door into tool belts: on clients it pushes the host's synced tool belt state here.
    /// Gameplay code reads IToolBelt instead.
    /// </summary>
    public interface ISyncedToolBelt : IToolBelt
    {
        /// <summary>Live change to a player's tool belt from the host; announces diff events and Changed.</summary>
        void ApplySyncedBelt(PlayerId player, IReadOnlyList<string> slots, int activeSlotIndex);

        /// <summary>Snapshot of a player's tool belt on join or load; announces ToolBeltChangedEvent and ActiveToolSlotChangedEvent.</summary>
        void RestoreBelt(PlayerId player, IReadOnlyList<string> slots, int activeSlotIndex);
    }
}
