namespace Novent.Gameplay.Shared.Content
{
    public sealed class LootEntryDef
    {
        public LootEntryDef(ITableRow row)
        {
            ItemId = row.Text("ItemID");
            Weight = row.Float("Weight");
            MinQuantity = row.Int("MinQuantity");
            MaxQuantity = row.Int("MaxQuantity");
        }

        public string ItemId { get; }

        public float Weight { get; }

        public int MinQuantity { get; }

        public int MaxQuantity { get; }
    }
}
