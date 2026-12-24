namespace Novent.Gameplay.Shared.Events
{
    /// <summary>Published on every machine.</summary>
    public readonly struct MilestoneReachedEvent
    {
        public MilestoneReachedEvent(string milestoneId)
        {
            MilestoneId = milestoneId;
        }

        public string MilestoneId { get; }
    }
}
