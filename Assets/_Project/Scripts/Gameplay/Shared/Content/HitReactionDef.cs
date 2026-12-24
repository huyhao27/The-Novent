namespace Novent.Gameplay.Shared.Content
{
    /// <summary>HitReaction.csv: what a hit does besides costing Oxy.</summary>
    public sealed class HitReactionDef
    {
        public HitReactionDef(ITableRow row)
        {
            Id = row.Id;
            KnockbackSpeed = row.Float("KnockbackForce");
            KnockbackSeconds = row.Float("KnockbackDuration");
            ControlLockSeconds = row.Float("ControlLockDuration");
            InvulnerableSeconds = row.Float("PostHitInvulnerability");
            IsCaptureInterrupt = row.Bool("InterruptCapture");
            IsMiningInterrupt = row.Bool("InterruptMining");
            IsInteractionInterrupt = row.Bool("InterruptInteraction");
        }

        public string Id { get; }

        public float KnockbackSpeed { get; }

        public float KnockbackSeconds { get; }

        public float ControlLockSeconds { get; }

        public float InvulnerableSeconds { get; }

        public bool IsCaptureInterrupt { get; }

        public bool IsMiningInterrupt { get; }

        public bool IsInteractionInterrupt { get; }
    }
}
