using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>A side room of the belt; some are plugged with rocks each trip.</summary>
    internal sealed class PocketData
    {
        public string Id;
        public string Name;
        public string Depth;
        public List<PocketOpening> Mouths;
        public List<PocketOpening> Rooms;

        /// <summary>Where the rocks go when the pocket is closed.</summary>
        public List<MapPoint> Plugs;
    }
}
