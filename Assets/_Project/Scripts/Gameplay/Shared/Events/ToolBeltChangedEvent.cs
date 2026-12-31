using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// A player's tool belt slots or slot count changed or was restored.
    /// Published on the host and on clients receiving synced tool belt state.
    /// </summary>
    public readonly struct ToolBeltChangedEvent
    {
        public ToolBeltChangedEvent(PlayerId player, int slotCount)
        {
            Player = player;
            SlotCount = slotCount;
        }

        public PlayerId Player { get; }

        public int SlotCount { get; }
    }
}
