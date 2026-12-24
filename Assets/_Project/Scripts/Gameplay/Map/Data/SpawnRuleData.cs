using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>One SpawnEntry: a node or species that may appear in a chunk type or depth, by weight.</summary>
    internal sealed class SpawnRuleData
    {
        public string ContentId;
        public bool IsCreature;
        public double Weight;

        /// <summary>Chunk types a resource node appears in.</summary>
        public List<string> ChunkTypes;

        /// <summary>Depths a species appears in.</summary>
        public List<string> DepthTags;
        public List<string> HabitatTags;
        public List<string> PhaseIds;

        public bool IsAllowedIn(string phaseId)
        {
            return PhaseIds.Count == 0 || PhaseIds.Contains(phaseId);
        }
    }
}
