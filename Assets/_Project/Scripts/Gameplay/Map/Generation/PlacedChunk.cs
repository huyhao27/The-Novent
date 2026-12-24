using System;
using Novent.Gameplay.Map.Data;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>
    /// A chunk laid into a cell, turned a little so its wrecks do not line up with the grid. Turns chunk positions
    /// into map positions.
    /// </summary>
    internal sealed class PlacedChunk
    {
        private readonly double _halfWidth;
        private readonly double _halfDepth;
        private readonly double _centerX;
        private readonly double _centerZ;
        private readonly double _cos;
        private readonly double _sin;

        public PlacedChunk(BeltData belt, BeltCell cell, ChunkData chunk, double tiltDegrees)
        {
            Cell = cell;
            Chunk = chunk;
            TiltDegrees = tiltDegrees;
            _halfWidth = belt.ChunkWidth / 2;
            _halfDepth = belt.ChunkDepth / 2;
            _centerX = (cell.Column + 0.5) * belt.ChunkWidth;
            _centerZ = belt.GridOriginZ + (cell.Row + 0.5) * belt.ChunkDepth;
            double radians = tiltDegrees * Math.PI / 180;
            _cos = Math.Cos(radians);
            _sin = Math.Sin(radians);
        }

        public BeltCell Cell { get; }

        public ChunkData Chunk { get; }

        public double TiltDegrees { get; }

        public MapPoint ToMap(MapPoint local)
        {
            double u = local.X - _halfWidth;
            double v = local.Z - _halfDepth;
            return new MapPoint(_centerX + u * _cos - v * _sin, _centerZ + u * _sin + v * _cos);
        }
    }
}
