namespace Novent.Gameplay.Map.Data
{
    /// <summary>The current that turns flyers back at the open rim. Distances in u, speeds in u/s.</summary>
    internal sealed class RimData
    {
        /// <summary>Free strip outside the shore before the current grips.</summary>
        public double CalmWidth;
        public double PushSpeed;
        public double RampSeconds;

        /// <summary>How deep past the grip line it aims, and how deep it lets go.</summary>
        public double TargetDepth;
        public double ReleaseDepth;
        public double ReleaseDeceleration;

        /// <summary>Share of the push that may pull sideways, back to where the flyer left.</summary>
        public double SideRatio;
        public double SideDeadZone;
        public double InputFactor;

        /// <summary>Hard stop beyond the grip line, only there to catch errors.</summary>
        public double HardLimitDistance;
    }
}
