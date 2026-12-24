namespace Novent.Gameplay.Shared.Content
{
    /// <summary>StasisProfile.csv: what the Stasis Gun does to this species.</summary>
    public sealed class StasisDef
    {
        public StasisDef(ITableRow row)
        {
            IsImmune = row.Bool("StasisImmune");
            DurationMultiplier = row.Float("StasisDurationMultiplier", 1f);
            CanHandCapture = row.Bool("CanCaptureDuringStasis");
            DriftSpeed = row.Float("StasisDriftSpeed");
            WakeSeconds = row.Float("WakeRecoveryDuration");
        }

        public bool IsImmune { get; }

        public float DurationMultiplier { get; }

        public bool CanHandCapture { get; }

        public float DriftSpeed { get; }

        public float WakeSeconds { get; }
    }
}
