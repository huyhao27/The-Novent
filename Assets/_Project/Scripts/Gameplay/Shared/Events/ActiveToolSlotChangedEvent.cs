using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// A player's active tool belt slot or the tool held in that slot changed.
    /// Published on the host and on clients receiving synced tool belt state.
    /// </summary>
    public readonly struct ActiveToolSlotChangedEvent
    {
        public ActiveToolSlotChangedEvent(
            PlayerId player,
            int previousSlotIndex,
            int currentSlotIndex,
            string previousToolId,
            string currentToolId)
        {
            Player = player;
            PreviousSlotIndex = previousSlotIndex;
            CurrentSlotIndex = currentSlotIndex;
            PreviousToolId = previousToolId ?? string.Empty;
            CurrentToolId = currentToolId ?? string.Empty;
        }

        public PlayerId Player { get; }

        public int PreviousSlotIndex { get; }

        public int CurrentSlotIndex { get; }

        public string PreviousToolId { get; }

        public string CurrentToolId { get; }
    }
}
