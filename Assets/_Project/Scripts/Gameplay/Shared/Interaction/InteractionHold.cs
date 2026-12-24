namespace Novent.Gameplay.Shared.Interaction
{
    /// <summary>The hold in progress, for the progress ring.</summary>
    public readonly struct InteractionHold
    {
        public InteractionHold(InteractionOption option, float progress)
        {
            Option = option;
            Progress = progress;
        }

        public InteractionOption Option { get; }

        /// <summary>0–1.</summary>
        public float Progress { get; }
    }
}
