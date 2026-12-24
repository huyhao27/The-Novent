namespace Novent.Gameplay.Shared.Content
{
    /// <summary>Milestone.csv: story milestones of the chapter, in order.</summary>
    public sealed class MilestoneDef
    {
        public MilestoneDef(ITableRow row)
        {
            Id = row.Id;
            Name = row.Text("Name");
            SceneId = row.Text("SceneID", null);
        }

        public string Id { get; }

        public string Name { get; }

        /// <summary>Dialogue scene queued when reached; null = none.</summary>
        public string SceneId { get; }
    }
}
