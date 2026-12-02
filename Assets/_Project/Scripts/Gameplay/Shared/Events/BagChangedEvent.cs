using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// A player's bag changed (Delta &gt; 0 added, Delta &lt; 0 removed, Delta == 0 snapshot/restore).
    /// Published on the host and on clients receiving synced bag state.
    /// </summary>
    public readonly struct BagChangedEvent
    {
        public BagChangedEvent(PlayerId player, string itemId, int delta, int newAmount)
        {
            Player = player;
            ItemId = itemId;
            Delta = delta;
            NewAmount = newAmount;
        }

        public PlayerId Player { get; }

        public string ItemId { get; }

        public int Delta { get; }

        public int NewAmount { get; }
    }
}
