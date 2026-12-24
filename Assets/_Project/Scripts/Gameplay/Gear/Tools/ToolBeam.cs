namespace Novent.Gameplay.Gear.Tools
{
    /// <summary>The beam a tool keeps on a target, as HUD and views need it.</summary>
    public readonly struct ToolBeam
    {
        public static readonly ToolBeam None = default;

        public ToolBeam(string targetId, float progress, float grace, bool isSlipping)
        {
            TargetId = targetId;
            Progress = progress;
            Grace = grace;
            IsSlipping = isSlipping;
        }

        /// <summary>Creature or node; null = no beam.</summary>
        public string TargetId { get; }

        /// <summary>0–1 of a capture; 0 for tools that do not capture.</summary>
        public float Progress { get; }

        /// <summary>0–1 of the grace period left.</summary>
        public float Grace { get; }

        public bool IsSlipping { get; }

        public bool IsActive => TargetId != null;
    }
}
