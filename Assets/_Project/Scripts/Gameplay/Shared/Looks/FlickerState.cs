namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>What a lamp wants to do at a moment, before anyone asked whether it may.</summary>
    public readonly struct FlickerState
    {
        public FlickerState(float level)
        {
            Level = level;
            IdleLevel = level;
            Beat = 0;
            Step = FlickerMath.NoChange;
        }

        public FlickerState(float level, float idleLevel, int beat, int step)
        {
            Level = level;
            IdleLevel = idleLevel;
            Beat = beat;
            Step = step;
        }

        public float Level { get; }

        /// <summary>The level it keeps when the change is refused.</summary>
        public float IdleLevel { get; }

        /// <summary>Number of the period the change belongs to.</summary>
        public int Beat { get; }

        /// <summary>Number of the change within its period, or NoChange while the eye sees none.</summary>
        public int Step { get; }

        public bool IsChange => Step != FlickerMath.NoChange;
    }
}
