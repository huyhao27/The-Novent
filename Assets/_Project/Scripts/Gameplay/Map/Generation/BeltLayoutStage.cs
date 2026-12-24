using System;
using System.Collections.Generic;
using Novent.Gameplay.Map.Data;
using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>
    /// First half of an attempt: which pockets are open, which chunk fills each cell, and the rocks in between.
    /// The order of the random draws is part of the result.
    /// </summary>
    internal sealed class BeltLayoutStage
    {
        /// <summary>Narrowest gap between two solids, u: wide enough to fly through on purpose.</summary>
        public const double MinPassage = 3;

        // The way through The Keel is never closed.
        private const string AlwaysOpenPocket = "NG-4";
        private const double MinTilt = 8;
        private const double MaxTilt = 24;

        // Near is kept airy: most rocks of its chunks are left out.
        private const string AiryDepth = "Near";
        private const double AiryRockSkip = 0.8;
        private const string Rock = "Asteroid";
        private const string Wreck = "Wreck";
        private const int ClusterTries = 40;
        private const double PocketReach = 5;

        // Pockets opened per depth on top of The Keel, and loose rock clusters: Far is three times as dense as Near.
        private static readonly (string Depth, int Pockets, int RockClusters)[] s_depths =
        {
            ("Near", 1, 1), ("Mid", 2, 5), ("Far", 3, 40)
        };

        private static readonly (int Column, int Row)[] s_neighbours = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        private readonly BeltData _belt;
        private readonly Mulberry32 _random;
        private readonly ClearSpace _clear;
        private readonly ObstacleField _obstacles;

        public BeltLayoutStage(BeltData belt, ClearSpace clear, Mulberry32 random)
        {
            _belt = belt;
            _random = random;
            _clear = clear;
            _obstacles = new ObstacleField(belt.Fixtures);
        }

        /// <summary>Null when a pocket meant to be open cannot be reached.</summary>
        public BeltLayout Build()
        {
            HashSet<string> open = OpenPockets();
            foreach (PocketData pocket in _belt.Pockets)
            {
                if (!open.Contains(pocket.Id))
                {
                    Plug(pocket);
                }
            }

            List<PlacedChunk> chunks = PlaceChunks();
            PlaceChunkObstacles(chunks);
            foreach ((string depth, _, int count) in s_depths)
            {
                PlaceRockClusters(depth, count);
            }

            var layout = new BeltLayout
            {
                Obstacles = _obstacles,
                Clear = _clear,
                OpenPockets = open,
                Chunks = chunks,
                Reach = new ReachMap(_belt.Outline, _obstacles.All, MinPassage / 2, InsideAirlock()),
                PocketCenters = new List<MapPoint>()
            };
            foreach (PocketData pocket in _belt.Pockets)
            {
                if (open.Contains(pocket.Id))
                {
                    layout.PocketCenters.Add(pocket.Rooms.Count > 0 ? pocket.Rooms[0].Center : _belt.KeelCenter);
                }
            }

            return layout.PocketCenters.TrueForAll(center => layout.Reach.CanReach(center, PocketReach)) ? layout : null;
        }

        // The airlock's own pillars crowd the start point, so the flood begins a few steps out.
        private MapPoint InsideAirlock()
        {
            const double stepsOut = 6;
            return new MapPoint(_belt.PlayerStart.X + stepsOut, _belt.PlayerStart.Z);
        }

        private HashSet<string> OpenPockets()
        {
            var open = new HashSet<string> { AlwaysOpenPocket };
            foreach ((string depth, int count, _) in s_depths)
            {
                List<PocketData> pockets = _random.Shuffled(
                    _belt.Pockets.FindAll(pocket => pocket.Depth == depth && pocket.Id != AlwaysOpenPocket));
                for (int i = 0; i < Math.Min(count, pockets.Count); i++)
                {
                    open.Add(pockets[i].Id);
                }
            }

            return open;
        }

        // Rocks with a hull piece every third place, so a closed neck reads as rubble and not as a wall.
        private void Plug(PocketData pocket)
        {
            const double height = 1.6;
            for (int i = 0; i < pocket.Plugs.Count; i++)
            {
                MapPoint at = pocket.Plugs[i];
                bool isWreck = i % 3 == 1;
                SolidShape shape = isWreck ? SolidShape.Box(at.X, at.Z, 3, 2.8, i * 37) : SolidShape.Circle(at.X, at.Z, 1.5);
                _obstacles.Add(new SolidData($"BIT-{pocket.Id}-{i + 1}", isWreck ? Wreck : Rock, shape, height));
            }
        }

        private List<PlacedChunk> PlaceChunks()
        {
            var placed = new List<PlacedChunk>();
            var byCell = new Dictionary<(int, int), PlacedChunk>();
            foreach (BeltCell cell in _belt.Cells)
            {
                if (!cell.TakesChunk)
                {
                    continue;
                }

                List<ChunkData> candidates = _belt.Chunks.FindAll(
                    chunk => chunk.DepthTags.Contains(cell.Depth) && FitsNeighbours(chunk, cell, byCell));
                Dictionary<string, double> typeWeights = _belt.Spawns.Of(cell.Depth).TypeWeights;
                var perType = new Dictionary<string, int>();
                foreach (ChunkData chunk in candidates)
                {
                    perType.TryGetValue(chunk.Type, out int count);
                    perType[chunk.Type] = count + 1;
                }

                // The type decides the share; chunks of one type split it evenly.
                ChunkData picked = _random.PickWeighted(candidates, chunk => typeWeights[chunk.Type] / perType[chunk.Type]);
                double side = _random.Next() < 0.5 ? -1 : 1;
                var chunkInCell = new PlacedChunk(_belt, cell, picked, side * _random.Range(MinTilt, MaxTilt));
                placed.Add(chunkInCell);
                byCell.Add((cell.Column, cell.Row), chunkInCell);
            }

            return placed;
        }

        private static bool FitsNeighbours(ChunkData chunk, BeltCell cell, Dictionary<(int, int), PlacedChunk> placed)
        {
            foreach ((int column, int row) in s_neighbours)
            {
                if (placed.TryGetValue((cell.Column + column, cell.Row + row), out PlacedChunk neighbour)
                    && (neighbour.Chunk.RootId == chunk.RootId || (neighbour.Chunk.IsHighRisk && chunk.IsHighRisk)))
                {
                    return false;
                }
            }

            return true;
        }

        private void PlaceChunkObstacles(List<PlacedChunk> chunks)
        {
            foreach (PlacedChunk placed in chunks)
            {
                bool isAiry = placed.Cell.Depth == AiryDepth;
                foreach (ChunkObstacle obstacle in placed.Chunk.Obstacles)
                {
                    if (isAiry && obstacle.Kind == Rock && _random.Next() < AiryRockSkip)
                    {
                        continue;
                    }

                    MapPoint at = placed.ToMap(obstacle.Center);
                    SolidShape shape = obstacle.IsCircle
                        ? SolidShape.Circle(at.X, at.Z, obstacle.Radius)
                        : SolidShape.Box(at.X, at.Z, obstacle.Size.X, obstacle.Size.Z, obstacle.RotationDegrees + placed.TiltDegrees);
                    var solid = new SolidData($"{placed.Cell.Name}:{obstacle.Id}", obstacle.Kind, shape, obstacle.Height);
                    if (CanStand(solid))
                    {
                        _obstacles.Add(solid);
                    }
                }
            }
        }

        /// <summary>Clusters of touching rocks; a cluster stands whole or not at all.</summary>
        private void PlaceRockClusters(string depth, int count)
        {
            int placed = 0;
            for (int attempt = 0; placed < count && attempt < count * ClusterTries; attempt++)
            {
                double x = _random.Range(_belt.Outline.MinX, _belt.Outline.MaxX);
                double z = _random.Range(_belt.Outline.MinZ, _belt.Outline.MaxZ);
                if (_belt.DepthAt(x, z) != depth)
                {
                    continue;
                }

                List<SolidData> cluster = RollCluster($"DA-{depth}-{placed + 1}", new MapPoint(x, z));
                if (cluster.TrueForAll(CanStand))
                {
                    cluster.ForEach(_obstacles.Add);
                    placed++;
                }
            }
        }

        private List<SolidData> RollCluster(string id, MapPoint at)
        {
            const int minRocks = 4;
            const int extraRocks = 4;
            const double minRadius = 1;
            const double maxRadius = 2.6;
            const double overlap = 0.85;
            var rocks = new List<SolidData>();
            int count = minRocks + _random.Index(extraRocks);
            double x = at.X;
            double z = at.Z;
            double lastRadius = 0;
            for (int i = 0; i < count; i++)
            {
                double radius = _random.Range(minRadius, maxRadius);
                if (i > 0)
                {
                    double angle = _random.Next() * Math.PI * 2;
                    double distance = (lastRadius + radius) * overlap;
                    x += Math.Cos(angle) * distance;
                    z += Math.Sin(angle) * distance;
                }

                double height = Math.Floor(radius * 110 + 0.5) / 100;
                rocks.Add(new SolidData($"{id}-{i + 1}", Rock, SolidShape.Circle(x, z, radius), height));
                lastRadius = radius;
            }

            return rocks;
        }

        private bool CanStand(SolidData solid)
        {
            return _clear.Allows(solid) && _obstacles.FitsBeside(solid, MinPassage - SolidShape.TouchTolerance);
        }
    }
}
