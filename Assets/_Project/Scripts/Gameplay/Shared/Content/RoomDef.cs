namespace Novent.Gameplay.Shared.Content
{
    /// <summary>Room.csv: station rooms and what repairing them needs.</summary>
    public sealed class RoomDef
    {
        public RoomDef(ITableRow row)
        {
            Id = row.Id;
            Name = row.Text("Name");
            RepairRecipeId = row.Text("RepairRecipeID", null);
            RequiredMilestoneId = row.Text("RequiredMilestoneID", null);
            LockedReasonKey = row.Text("LockedReasonKey", null);
            UnlocksKey = row.Text("UnlocksKey", null);
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>Null for rooms that work from the start.</summary>
        public string RepairRecipeId { get; }

        public string RequiredMilestoneId { get; }

        public string LockedReasonKey { get; }

        public string UnlocksKey { get; }
    }
}
