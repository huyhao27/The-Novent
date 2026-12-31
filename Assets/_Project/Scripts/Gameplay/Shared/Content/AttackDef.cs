namespace Novent.Gameplay.Shared.Content
{
    /// <summary>AttackPattern.csv. Seconds, u, u/s, Oxy.</summary>
    public sealed class AttackDef
    {
        public AttackDef(ITableRow row, HitReactionDef reaction)
        {
            Id = row.Id;
            Type = row.Text("AttackType");
            Weight = row.Float("SelectionWeight", 1f);
            MinRange = row.Float("MinActivationRange");
            MaxRange = row.Float("MaxActivationRange");
            Length = row.Float("AttackLength");
            Width = row.Float("AttackWidth");
            Radius = row.Float("AttackRadius");
            Angle = row.Float("AttackAngle");
            MoveSpeed = row.Float("AttackMoveSpeed");
            WallStopGap = row.Float("WallStopGap");
            BackstepRun = row.Float("BackstepRun");
            BackstepSpeed = row.Float("BackstepSpeed");
            OxygenDamage = row.Float("OxyDamage");
            TelegraphSeconds = row.Float("TelegraphDuration");
            ActiveSeconds = row.Float("ActiveDuration");
            RecoverySeconds = row.Float("RecoveryDuration");
            CooldownSeconds = row.Float("Cooldown");
            IsTargetLockedAtStart = row.Text("TargetLockTiming") == "StartTelegraph";
            Reaction = reaction;
        }

        public string Id { get; }

        /// <summary>Dash, Line, Area or Cone.</summary>
        public string Type { get; }

        public float Weight { get; }

        public float MinRange { get; }

        public float MaxRange { get; }

        public float Length { get; }

        public float Width { get; }

        public float Radius { get; }

        public float Angle { get; }

        public float MoveSpeed { get; }

        public float WallStopGap { get; }

        public float BackstepRun { get; }

        public float BackstepSpeed { get; }

        public float OxygenDamage { get; }

        public float TelegraphSeconds { get; }

        public float ActiveSeconds { get; }

        public float RecoverySeconds { get; }

        public float CooldownSeconds { get; }

        public bool IsTargetLockedAtStart { get; }

        public HitReactionDef Reaction { get; }
    }
}
