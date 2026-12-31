namespace Novent.Gameplay.Shared.Inventory
{
    /// <summary>An immutable item quantity entry exchanged across module borders.</summary>
    public readonly struct ItemStack
    {
        public ItemStack(string itemId, int amount)
        {
            ItemId = itemId;
            Amount = amount;
        }

        public string ItemId { get; }

        public int Amount { get; }
    }
}
