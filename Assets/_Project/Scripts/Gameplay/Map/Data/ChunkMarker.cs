using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>A spot of a chunk where something may be placed.</summary>
    internal sealed class ChunkMarker
    {
        /// <summary>Unique inside the chunk: R1, D2, B1, H1.</summary>
        public string Name;

        /// <summary>Resource, Creature, Beacon or Hazard.</summary>
        public string Type;
        public MapPoint Position;
        public List<string> HabitatTags;

        /// <summary>For a Hazard marker: the hazards it can carry, one of which is used.</summary>
        public List<HazardData> Hazards;

        /// <summary>Hand-placed position in the north-south mirror, where the mirrored spot does not work.</summary>
        public MapPoint? MirrorPosition;
    }
}
