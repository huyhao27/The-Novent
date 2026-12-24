namespace Novent.Gameplay.Shared.Content
{
    /// <summary>ItemDefinition.csv. Names are text keys "item.&lt;id&gt;".</summary>
    public sealed class ItemDef
    {
        public ItemDef(ITableRow row)
        {
            Id = row.Id;
            Name = row.Text("NameKey");
            Category = row.Text("Category");
            UnitWeightKg = row.Float("UnitWeightKg");
        }

        public string Id { get; }

        /// <summary>Name from the table, used when no text key exists.</summary>
        public string Name { get; }

        public string Category { get; }

        /// <summary>0 for specimens, whose weight is per animal.</summary>
        public float UnitWeightKg { get; }

        /// <summary>Quest items never count as lost: they can be found again where they were.</summary>
        public bool IsQuestItem => Category == "QuestItem";
    }
}
