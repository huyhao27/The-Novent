namespace Novent.Gameplay.Shared.Content
{
    /// <summary>Equipment.csv: tools the players own.</summary>
    public sealed class EquipmentDef
    {
        public EquipmentDef(ITableRow row)
        {
            Id = row.Id;
            Name = row.Text("Name");
            BlueprintId = row.Text("BlueprintID", null);
            IsKey = row.Bool("IsKey");
            IsStarting = row.Bool("IsStarting");
            Color = row.Text("Color", "#FFFFFF");
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>Null when the recipe needs no blueprint.</summary>
        public string BlueprintId { get; }

        /// <summary>A shared key item: owned by the crew, takes no belt slot.</summary>
        public bool IsKey { get; }

        public bool IsStarting { get; }

        public string Color { get; }
    }
}
