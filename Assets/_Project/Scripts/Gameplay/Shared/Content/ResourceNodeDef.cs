namespace Novent.Gameplay.Shared.Content
{
    /// <summary>ResourceNode.csv.</summary>
    public sealed class ResourceNodeDef
    {
        public ResourceNodeDef(ITableRow row)
        {
            Id = row.Id;
            Kind = row.Text("Kind");
            RequiredToolTag = row.Text("RequiredToolTags", null);
            RequiredTier = row.Int("RequiredMiningTier", 1);
            MaxDurability = row.Float("MaxDurability");
            OpenHoldSeconds = row.Float("OpenHoldDuration");
            LootTableId = row.Text("LootTableID");
        }

        public string Id { get; }

        /// <summary>Loose (press E), Node (needs a tool), Container (hold E).</summary>
        public string Kind { get; }

        public string RequiredToolTag { get; }

        public int RequiredTier { get; }

        public float MaxDurability { get; }

        public float OpenHoldSeconds { get; }

        public string LootTableId { get; }
    }
}
