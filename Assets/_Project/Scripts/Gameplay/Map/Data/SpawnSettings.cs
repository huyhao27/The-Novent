using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>Numbers that decide what is placed on the belt and how much of it.</summary>
    internal sealed class SpawnSettings
    {
        public List<DepthRules> Depths;
        public List<SpawnRuleData> Entries;
        public double ResourceFillRatio;
        public double CreatureFillRatio;
        public double ScrapMaxRatio;
        public int MaxClusterSize;
        public double ClusterRadius;
        public string HazardFirstChunkType;
        public double HazardBeaconDistance;
        public double CacheResourceDistance;
        public int BeaconColumnGap;
        public CreaturePlacementRules CreaturePlacement;

        /// <summary>Ore the depths near the station must hold together, so a bay can be repaired in a day.</summary>
        public List<string> RequiredNodeDepths;
        public List<(string ContentId, int Count)> RequiredNodes;

        /// <summary>Smallest and largest group per species id.</summary>
        public Dictionary<string, (int Min, int Max)> GroupSizes;

        /// <summary>Strip width of each hazard by profile id, and whether a body drifts along it.</summary>
        public Dictionary<string, (double Width, bool IsDrifting)> HazardShapes;

        /// <summary>Nodes picked up by hand; capped per cell so scrap does not crowd out ore.</summary>
        public HashSet<string> LooseNodes;

        public DepthRules Of(string depth)
        {
            foreach (DepthRules rules in Depths)
            {
                if (rules.Depth == depth)
                {
                    return rules;
                }
            }

            throw new KeyNotFoundException($"No spawn rules for depth {depth}.");
        }
    }
}
