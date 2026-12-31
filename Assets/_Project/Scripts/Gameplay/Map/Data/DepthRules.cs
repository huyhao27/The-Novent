using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>How one depth is filled.</summary>
    internal sealed class DepthRules
    {
        public string Depth;
        public double Density;
        public double HazardChunkRatio;
        public int CacheCount;

        /// <summary>Extra ore nodes as a share of the depth's ore, added after everything else.</summary>
        public double OreBonus;

        /// <summary>Share of each chunk type, by type name.</summary>
        public Dictionary<string, double> TypeWeights;

        /// <summary>Most groups of a species one cell may hold; a species not listed has no limit.</summary>
        public Dictionary<string, int> MaxGroupsPerCell;
    }
}
