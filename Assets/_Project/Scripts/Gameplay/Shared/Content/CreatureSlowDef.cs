namespace Novent.Gameplay.Shared.Content
{
    /// <summary>CreatureSlow.csv: speed factors when hurt, weak or on the beam. They multiply, down to a floor.</summary>
    public sealed class CreatureSlowDef
    {
        public CreatureSlowDef(ITableRow row)
        {
            HitFactor = row.Float("HitFactor", 1f);
            HitRecoverSeconds = row.Float("HitRecoverTime");
            HpMidRatio = row.Float("HpMidRatio");
            HpMidFactor = row.Float("HpMidFactor", 1f);
            HpLowRatio = row.Float("HpLowRatio");
            HpLowFactor = row.Float("HpLowFactor", 1f);
            HeldEndFactor = row.Float("HeldEndFactor", 1f);
            MinFactor = row.Float("MinFactor");
        }

        /// <summary>Right after a hit, easing back to 1 over HitRecoverSeconds.</summary>
        public float HitFactor { get; }

        public float HitRecoverSeconds { get; }

        public float HpMidRatio { get; }

        public float HpMidFactor { get; }

        public float HpLowRatio { get; }

        public float HpLowFactor { get; }

        /// <summary>On the beam, reached when capture is almost done.</summary>
        public float HeldEndFactor { get; }

        public float MinFactor { get; }
    }
}
