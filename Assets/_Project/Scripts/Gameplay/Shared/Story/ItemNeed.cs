namespace Novent.Gameplay.Shared.Story
{
    /// <summary>One material of the next repair: how much is at hand and how much it takes.</summary>
    public readonly struct ItemNeed
    {
        public ItemNeed(string itemId, int have, int need)
        {
            ItemId = itemId;
            Have = have;
            Need = need;
        }

        public string ItemId { get; }

        /// <summary>In storage and Cargo together, never more than needed.</summary>
        public int Have { get; }

        public int Need { get; }
    }
}
