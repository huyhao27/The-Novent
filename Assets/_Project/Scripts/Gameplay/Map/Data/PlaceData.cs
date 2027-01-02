namespace Novent.Gameplay.Map.Data
{
    /// <summary>A named place for the map screen: an area label, a passage or a landmark.</summary>
    internal sealed class PlaceData
    {
        public string Id;

        /// <summary>Null for a pocket's mouth, which shows whether the pocket is open this trip.</summary>
        public string Kind;

        public PocketData Pocket;
        public string Name;
        public string Note;
        public MapPoint From;
        public MapPoint To;
        public double DiscoveryRadius;
    }
}
