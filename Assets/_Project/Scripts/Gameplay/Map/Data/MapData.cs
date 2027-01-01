using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>The parsed map files.</summary>
    internal sealed class MapData
    {
        public BeltData Belt;
        public CinderData Cinder;

        /// <summary>A beacon becomes known when a flyer comes this close, u.</summary>
        public double BeaconDiscoveryRadius;

        /// <summary>Reach for picking up, opening and using a cache, u.</summary>
        public double PickupRadius;

        /// <summary>u around each flyer that the map screens uncover.</summary>
        public double RevealRadius;

        public List<MapRegion> Regions;
    }
}
