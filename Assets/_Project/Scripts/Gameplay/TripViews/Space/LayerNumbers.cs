namespace Novent.Gameplay.TripViews
{
    /// <summary>What the map file says about one background layer. Shares are 0–1.</summary>
    public struct LayerNumbers
    {
        public float MinHeight;
        public float MaxHeight;

        /// <summary>1 moves with the map, 0 stands still on screen.</summary>
        public float Parallax;
        public float Brightness;
        public float Saturation;

        /// <summary>u/s.</summary>
        public float MaxDriftSpeed;

        /// <summary>One loose piece drifts in every square of this size at most, u; 0 = none.</summary>
        public float FloatCell;

        /// <summary>Chance of a square to have one, by depth column from Ember.</summary>
        public float[] FloatChance;
    }
}
