using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>A cell of the belt's grid: filled with a chunk each trip, or hand-made with a few free spots.</summary>
    internal sealed class BeltCell
    {
        public int Column;
        public int Row;
        public string Depth;
        public bool TakesChunk;

        /// <summary>Free spots of a hand-made cell; empty when it has nothing to offer.</summary>
        public List<MapPoint> FreeSpots;

        public string Name => $"{Column}-{Row}";
    }
}
