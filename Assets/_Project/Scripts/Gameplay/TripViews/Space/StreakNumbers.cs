namespace Novent.Gameplay.TripViews
{
    /// <summary>What the map file says about the dust in the current round the belt.</summary>
    public struct StreakNumbers
    {
        /// <summary>u beyond the line where the current grips.</summary>
        public float From;
        public float To;

        /// <summary>Side of a cell that holds one streak, u.</summary>
        public float CellSize;
        public float MinLength;
        public float MaxLength;
        public float MaxWidth;
        public float MinSpeed;
        public float MaxSpeed;

        /// <summary>Between the shore and the grip line, u.</summary>
        public float CalmWidth;
        public float PushSpeed;
    }
}
