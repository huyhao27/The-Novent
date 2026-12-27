using System.Collections.Generic;
using Novent.Gameplay.Map.Data;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>What one trip puts into the belt.</summary>
    internal sealed class BeltPlan
    {
        /// <summary>Solids on top of the fixed ones.</summary>
        public List<SolidData> Solids = new();
        public HashSet<string> OpenPockets = new();
        public List<PlacedPoint> Nodes = new();
        public List<HazardData> Hazards = new();
        public List<PlacedPoint> Creatures = new();
        public List<PlacedPoint> Beacons = new();
        public List<PlacedPoint> Caches = new();
        public List<PlacedSight> Sights = new();
        public List<PlacedChunk> Chunks = new();

        /// <summary>Tries the seed took; 0 = none worked and this is the example map.</summary>
        public int Attempts;

        /// <summary>Keeps finds and groups off the spots every flyer heads for: beacons and oxygen caches.</summary>
        public bool IsAwayFromStops(MapPoint point, double distance)
        {
            return Caches.TrueForAll(cache => cache.Position.DistanceTo(point) >= distance)
                && Beacons.TrueForAll(beacon => beacon.Position.DistanceTo(point) >= distance);
        }
    }
}
