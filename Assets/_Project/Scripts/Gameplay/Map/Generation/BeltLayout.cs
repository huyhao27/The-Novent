using System.Collections.Generic;
using Novent.Gameplay.Map.Data;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>Obstacles of one attempt, before content.</summary>
    internal sealed class BeltLayout
    {
        /// <summary>Fixed solids first, then what this trip added.</summary>
        public ObstacleField Obstacles;
        public ClearSpace Clear;
        public HashSet<string> OpenPockets;
        public List<PlacedChunk> Chunks;
        public ReachMap Reach;

        /// <summary>One point inside every open pocket, which must stay reachable.</summary>
        public List<MapPoint> PocketCenters;
    }
}
