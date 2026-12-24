namespace Novent.Gameplay.Map.Data
{
    /// <summary>A node, creature group, beacon or cache at a fixed place on the map.</summary>
    internal sealed class PlacedPoint
    {
        public PlacedPoint(string id, string contentId, MapPoint position, string scope = null, int count = 0)
        {
            Id = id;
            ContentId = contentId;
            Position = position;
            Scope = scope;
            Count = count;
        }

        public string Id { get; }

        /// <summary>Resource node or species id; null for beacons and caches.</summary>
        public string ContentId { get; }

        public MapPoint Position { get; }

        /// <summary>Landmark or pocket it belongs to; a pocket's content only exists while the pocket is open.</summary>
        public string Scope { get; }

        /// <summary>Animals in a creature group.</summary>
        public int Count { get; }
    }
}
