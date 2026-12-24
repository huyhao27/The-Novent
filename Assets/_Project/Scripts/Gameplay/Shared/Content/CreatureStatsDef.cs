namespace Novent.Gameplay.Shared.Content
{
    /// <summary>CreatureStats.csv. Distances in u, weights in kg.</summary>
    public sealed class CreatureStatsDef
    {
        public CreatureStatsDef(ITableRow row)
        {
            MaxHp = row.Float("MaxHP");
            MinWeightKg = row.Float("MinWeight");
            MaxWeightKg = row.Float("MaxWeight");
            MinGroupSize = row.Int("MinGroupSize", 1);
            MaxGroupSize = row.Int("MaxGroupSize", 1);
            DetectionRadius = row.Float("DetectionRadius");
            DetectionAngle = row.Float("DetectionAngle", 360f);
            IsGroupFlee = row.Bool("GroupFleeEnabled");
            CollisionRadius = row.Float("CollisionRadius");
            HitboxRadius = row.Float("HitboxRadius", CollisionRadius);
        }

        public float MaxHp { get; }

        public float MinWeightKg { get; }

        public float MaxWeightKg { get; }

        public int MinGroupSize { get; }

        public int MaxGroupSize { get; }

        public float DetectionRadius { get; }

        /// <summary>Full cone, degrees.</summary>
        public float DetectionAngle { get; }

        public bool IsGroupFlee { get; }

        public float CollisionRadius { get; }

        public float HitboxRadius { get; }
    }
}
