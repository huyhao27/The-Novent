namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The crew bought something in the shop. Published on the host.</summary>
    public readonly struct ItemBoughtEvent
    {
        public ItemBoughtEvent(string entryId)
        {
            EntryId = entryId;
        }

        /// <summary>Row of ShopEntry.csv.</summary>
        public string EntryId { get; }
    }
}
