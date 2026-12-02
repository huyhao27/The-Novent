namespace Novent.Gameplay.Shared.Events
{
    /// <summary>
    /// The shared station storage changed (Delta &gt; 0 added, Delta &lt; 0 removed, Delta == 0 snapshot/restore).
    /// Published on every machine.
    /// </summary>
    public readonly struct StorageChangedEvent
    {
        public StorageChangedEvent(string itemId, int delta, int newAmount)
        {
            ItemId = itemId;
            Delta = delta;
            NewAmount = newAmount;
        }

        public string ItemId { get; }

        public int Delta { get; }

        public int NewAmount { get; }
    }
}
