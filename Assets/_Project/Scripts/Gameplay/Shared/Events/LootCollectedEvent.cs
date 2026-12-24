using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Something went into a player's Cargo. Published on that player's machine.</summary>
    public readonly struct LootCollectedEvent
    {
        public LootCollectedEvent(PlayerId player, string itemId, int quantity, bool isSpecimen)
        {
            Player = player;
            ItemId = itemId;
            Quantity = quantity;
            IsSpecimen = isSpecimen;
        }

        public PlayerId Player { get; }

        /// <summary>Item id, or species id when IsSpecimen.</summary>
        public string ItemId { get; }

        public int Quantity { get; }

        public bool IsSpecimen { get; }
    }
}
