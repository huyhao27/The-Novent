using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>Station Cinder, the same on every trip.</summary>
    internal sealed class CinderData
    {
        public MapArea Bounds;
        public MapPoint PlayerStart;
        public List<SolidData> Solids;
        public List<SolidData> Doors;
        public List<CinderZone> Zones;
        public List<CinderBeacon> Beacons;
        public List<CinderProp> Props;
        public List<HazardData> Hazards;
        public MapArea Exit;
        public double ExitSeconds;

        public CinderProp Prop(string id)
        {
            return Props.Find(prop => prop.Id == id) ?? throw new KeyNotFoundException($"Cinder has no prop {id}.");
        }
    }
}
