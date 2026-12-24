namespace Novent.Gameplay.Map.Data
{
    /// <summary>A hazard's path, in a chunk or on the map.</summary>
    internal sealed class HazardData
    {
        public string Id;
        public string ProfileId;
        public MapPoint Start;
        public MapPoint End;
        public double PhaseOffset;

        /// <summary>Landmark or pocket it belongs to; null when it was rolled.</summary>
        public string Scope;

        /// <summary>Hand-placed ends in the north-south mirror; null = mirror the normal ones.</summary>
        public HazardData Mirror;
    }
}
