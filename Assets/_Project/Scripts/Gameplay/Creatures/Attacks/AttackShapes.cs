namespace Novent.Gameplay.Creatures
{
    /// <summary>AttackType values of AttackPattern.csv.</summary>
    public static class AttackShapes
    {
        /// <summary>Rushes AttackLength forward and hits what the body passes.</summary>
        public const string Dash = "Dash";

        /// <summary>A stationary strip with AttackLength and AttackWidth.</summary>
        public const string Line = "Line";

        /// <summary>Everything within AttackRadius.</summary>
        public const string Area = "Area";

        /// <summary>Everything within AttackLength inside AttackAngle.</summary>
        public const string Cone = "Cone";
    }
}
