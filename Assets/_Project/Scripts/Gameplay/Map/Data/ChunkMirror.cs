using System;
using System.Collections.Generic;

namespace Novent.Gameplay.Map.Data
{
    /// <summary>
    /// Multiplies the hand-made chunks: north-south mirrored (-L), turned half way round (-LD, -D), and a second copy
    /// of each (-2), so a map can use a chunk several times under its own id. Boxes keep their rotation: a box turned
    /// half way round is itself, so its picture still fits. The order of the list is part of the seed's result.
    /// </summary>
    internal static class ChunkMirror
    {
        public static List<ChunkData> Expand(IReadOnlyList<ChunkData> originals, double width, double depth, string northSouth, string eastWest)
        {
            var all = new List<ChunkData>(originals);
            foreach (ChunkData chunk in originals)
            {
                all.Add(Copy(
                    chunk,
                    chunk.Id + northSouth,
                    point => new MapPoint(point.X, Round(depth - point.Z)),
                    true));
            }

            string both = northSouth + eastWest.TrimStart('-');
            int half = all.Count;
            for (int i = 0; i < half; i++)
            {
                bool isMirrored = i >= originals.Count;
                string id = isMirrored ? originals[i - originals.Count].Id + eastWest : all[i].Id + both;
                all.Add(Copy(all[i], id, point => new MapPoint(Round(width - point.X), Round(depth - point.Z)), false));
            }

            int maxUses = 1;
            foreach (ChunkData chunk in originals)
            {
                maxUses = Math.Max(maxUses, chunk.MaxUses);
            }

            int unique = all.Count;
            for (int use = 2; use <= maxUses; use++)
            {
                for (int i = 0; i < unique; i++)
                {
                    if (all[i].MaxUses >= use)
                    {
                        all.Add(Copy(all[i], $"{all[i].Id}-{use}", point => point, false));
                    }
                }
            }

            return all;
        }

        private static ChunkData Copy(ChunkData source, string id, Func<MapPoint, MapPoint> move, bool useMirrorPositions)
        {
            return new ChunkData
            {
                Id = id,
                RootId = source.RootId,
                Type = source.Type,
                IsHighRisk = source.IsHighRisk,
                MaxUses = source.MaxUses,
                DepthTags = source.DepthTags,
                Obstacles = source.Obstacles.ConvertAll(obstacle => obstacle.MovedTo(move(obstacle.Center))),
                Markers = source.Markers.ConvertAll(marker => new ChunkMarker
                {
                    Name = marker.Name,
                    Type = marker.Type,
                    HabitatTags = marker.HabitatTags,
                    Position = useMirrorPositions && marker.MirrorPosition.HasValue ? marker.MirrorPosition.Value : move(marker.Position),
                    Hazards = marker.Hazards.ConvertAll(hazard => Copy(hazard, move, useMirrorPositions))
                }),
                SightPosition = source.SightPosition.HasValue ? move(source.SightPosition.Value) : (MapPoint?)null
            };
        }

        private static HazardData Copy(HazardData source, Func<MapPoint, MapPoint> move, bool useMirrorPositions)
        {
            HazardData mirror = useMirrorPositions ? source.Mirror : null;
            return new HazardData
            {
                Id = source.Id,
                ProfileId = source.ProfileId,
                Start = mirror?.Start ?? move(source.Start),
                End = mirror?.End ?? move(source.End),
                PhaseOffset = source.PhaseOffset
            };
        }

        // Subtracting from the chunk size leaves noise in the last digits; the files are written with six decimals.
        private static double Round(double value)
        {
            return Math.Round(value * 1e6) / 1e6;
        }
    }
}
