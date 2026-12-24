using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>A block of the belt a cell can be filled with. Positions are inside the chunk, from its south-west corner.</summary>
    internal sealed class ChunkData
    {
        public string Id;

        /// <summary>The hand-made chunk this one mirrors; its own id when it is one. Neighbours never share it.</summary>
        public string RootId;

        /// <summary>OpenArea, Corridor, CreatureNest, LargeWreck or RewardArea.</summary>
        public string Type;
        public bool IsHighRisk;
        public int MaxUses;
        public List<string> DepthTags;
        public List<ChunkObstacle> Obstacles;
        public List<ChunkMarker> Markers;
        public MapPoint? SightPosition;

        public bool IsMirror => Id != RootId;
    }
}
