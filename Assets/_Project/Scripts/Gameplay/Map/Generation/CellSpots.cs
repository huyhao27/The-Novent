using System.Collections.Generic;
using Novent.Gameplay.Map.Data;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>A cell and the spots left in it once the obstacles stand.</summary>
    internal sealed class CellSpots
    {
        public CellSpots(BeltCell cell, string chunkType, PlacedChunk chunk)
        {
            Cell = cell;
            ChunkType = chunkType;
            Chunk = chunk;
        }

        public BeltCell Cell { get; }

        public string ChunkType { get; }

        /// <summary>Null in a hand-made cell.</summary>
        public PlacedChunk Chunk { get; }

        public List<FreeSpot> Resources { get; set; } = new();

        public List<FreeSpot> Creatures { get; set; } = new();

        public List<FreeSpot> Beacons { get; set; } = new();
    }
}
