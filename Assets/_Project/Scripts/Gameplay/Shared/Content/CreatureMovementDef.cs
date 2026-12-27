namespace Novent.Gameplay.Shared.Content
{
    /// <summary>CreatureMovement.csv, u/s and u/s². Zero = the species does not use that speed.</summary>
    public sealed class CreatureMovementDef
    {
        private const float DefaultStuckRepathSeconds = 0.5f;
        private const float DefaultStuckGiveUpSeconds = 3f;
        private const float DefaultWallStunSeconds = 0.6f;

        public CreatureMovementDef(ITableRow row)
        {
            PatrolSpeed = row.Float("PatrolSpeed");
            ChaseSpeed = row.Float("ChaseSpeed");
            FleeSpeed = row.Float("FleeSpeed");
            Acceleration = row.Float("Acceleration");
            Deceleration = row.Float("Deceleration");
            TurnSpeed = row.Float("TurnSpeed");
            DriftSpeed = row.Float("DriftSpeed", PatrolSpeed);
            ReturnSpeed = row.Float("ReturnSpeed", DriftSpeed);
            StuckRepathSeconds = row.Float("StuckRepathTime", DefaultStuckRepathSeconds);
            StuckGiveUpSeconds = row.Float("StuckGiveUpTime", DefaultStuckGiveUpSeconds);
            WallStunSeconds = row.Float("WallStunDuration", DefaultWallStunSeconds);
        }

        public float PatrolSpeed { get; }

        public float ChaseSpeed { get; }

        public float FleeSpeed { get; }

        public float Acceleration { get; }

        public float Deceleration { get; }

        /// <summary>Degrees per second.</summary>
        public float TurnSpeed { get; }

        /// <summary>Calm speed; falls back to PatrolSpeed.</summary>
        public float DriftSpeed { get; }

        /// <summary>Going home; falls back to DriftSpeed.</summary>
        public float ReturnSpeed { get; }

        /// <summary>Getting nowhere for this long makes it look for another way.</summary>
        public float StuckRepathSeconds { get; }

        /// <summary>Getting nowhere for this long makes it give up what it is after.</summary>
        public float StuckGiveUpSeconds { get; }

        /// <summary>Extra recovery after a rush into something solid; 0 = the rush just slides along it.</summary>
        public float WallStunSeconds { get; }
    }
}
