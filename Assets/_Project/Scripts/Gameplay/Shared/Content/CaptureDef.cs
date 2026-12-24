namespace Novent.Gameplay.Shared.Content
{
    /// <summary>CaptureProfile.csv: how the Tether takes this species alive.</summary>
    public sealed class CaptureDef
    {
        public CaptureDef(ITableRow row)
        {
            MinTier = row.Int("MinCaptureTier", 1);
            Resistance = row.Float("CaptureResistance");
            ResistanceAtZeroHp = row.Float("ResistanceAtZeroHP");
            MaxHpRatio = row.Float("MaxCaptureHPRatio", 1f);
            Seconds = row.Float("CaptureDuration");
            AngleTolerance = row.Float("TrackingAngleTolerance");
            Range = row.Float("CaptureRange");
            GraceSeconds = row.Float("GracePeriod");
            GraceRecoverySeconds = row.Float("GraceRecoveryTime");
            MoveSpeedMultiplier = row.Float("CaptureMoveSpeedMultiplier", 1f);
            HandSeconds = row.Float("HandCaptureDuration");
            HandRange = row.Float("HandCaptureRange");
        }

        public int MinTier { get; }

        public float Resistance { get; }

        /// <summary>Share of Resistance left at 0 HP.</summary>
        public float ResistanceAtZeroHp { get; }

        /// <summary>Must be at or below this share of max HP before the beam holds.</summary>
        public float MaxHpRatio { get; }

        public float Seconds { get; }

        /// <summary>Degrees the aim may be off.</summary>
        public float AngleTolerance { get; }

        public float Range { get; }

        public float GraceSeconds { get; }

        public float GraceRecoverySeconds { get; }

        public float MoveSpeedMultiplier { get; }

        /// <summary>0 = cannot be taken by hand.</summary>
        public float HandSeconds { get; }

        public float HandRange { get; }
    }
}
