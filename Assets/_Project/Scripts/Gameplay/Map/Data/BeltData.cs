using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>Everything about the outer belt that does not change between trips.</summary>
    internal sealed class BeltData
    {
        public MapOutline Outline;
        public List<MapOutline> Holes;
        public List<DepthArea> DepthAreas;

        /// <summary>The hollow inside The Keel: loose rocks stay out of it.</summary>
        public MapOutline KeelInterior;
        public MapPoint KeelCenter;
        public List<BeltCell> Cells;
        public double ChunkWidth;
        public double ChunkDepth;
        public double GridOriginZ;
        public List<List<MapPoint>> MainRoutes;
        public List<List<MapPoint>> SideRoutes;

        /// <summary>Room to fly around Cinder's entrance.</summary>
        public MapArea CinderClearing;
        public List<PocketData> Pockets;
        public List<ChunkData> Chunks;
        public List<SightData> Sights;

        /// <summary>Banks, landmarks, station hull and Shatterline.</summary>
        public List<SolidData> Fixtures;
        public ExampleMapData Example;
        public SpawnSettings Spawns;
        public RimData Rim;
        public MapArea Bounds;
        public MapArea Corridor;
        public MapPoint PlayerStart;
        public double PlayerFacingDegrees;
        public List<PlaceData> Places;
        public double CacheAmount;
        public double CacheHoldSeconds;
        public int CacheUseLimit;
        public MapArea CinderEntrance;
        public double CinderEnterSeconds;
        public MapPoint CinderReturn;
        public double CinderReturnFacingDegrees;

        public string DepthAt(double x, double z)
        {
            foreach (DepthArea area in DepthAreas)
            {
                foreach (MapOutline ring in area.Rings)
                {
                    if (ring.Contains(x, z))
                    {
                        return area.Depth;
                    }
                }
            }

            return null;
        }

        public bool IsInHole(double x, double z)
        {
            foreach (MapOutline hole in Holes)
            {
                if (hole.Contains(x, z))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
