using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>
    /// The hand-checked map. Its landmark and pocket content is on every map; all of it is used when no attempt of a
    /// seed works out.
    /// </summary>
    internal sealed class ExampleMapData
    {
        public List<SolidData> Solids;
        public List<PlacedPoint> Nodes;
        public List<HazardData> Hazards;
        public List<PlacedPoint> Beacons;
        public List<PlacedPoint> Caches;
    }
}
