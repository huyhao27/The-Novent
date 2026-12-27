using System.Collections.Generic;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Loose wreckage of the nearest layer, worked out from the trip's seed: the same for the whole crew.</summary>
    public static class DriftingField
    {
        /// <summary>No piece further than this from the middle of the screen shows, u.</summary>
        public const float Reach = 15f;

        private const int SaltsPerSeed = 16;
        private const int SideSalt = 1;
        private const int DepthSalt = 2;
        private const int KeepSalt = 3;
        private const int ShareSalt = 4;
        private const int RateSalt = 5;
        private const int PhaseSalt = 6;
        private const int HeadingSalt = 7;
        private const int HeightSalt = 8;
        private const int TiltSalt = 10;
        private const int TurnSalt = 11;
        private const int ArtSalt = 12;
        // Pieces keep away from the edges of their square.
        private const float Margin = 0.15f;
        private const float SlowestRate = 0.15f;
        private const float RateSpread = 0.15f;
        private const float SpeedShare = 0.8f;
        private const float TiltSpread = 0.3f;
        private const float Turn = 0.14f;
        private const float TurnRate = 0.2f;

        /// <param name="into">Emptied first.</param>
        /// <param name="isStill">Nothing moves; the pieces stay where they would be without drifting.</param>
        /// <param name="share">Of the pieces to show at all.</param>
        public static void Collect(List<DriftingPiece> into, in LayerNumbers layer, LayerCoverage areas, uint seed, Vector2 focus,
            float time, bool isStill, float share)
        {
            into.Clear();
            if (layer.FloatCell <= 0f)
            {
                return;
            }

            var from = Vector2Int.FloorToInt((focus - Vector2.one * Reach) / layer.FloatCell);
            var to = Vector2Int.FloorToInt((focus + Vector2.one * Reach) / layer.FloatCell);
            for (var x = from.x; x <= to.x; x++)
            {
                for (var y = from.y; y <= to.y; y++)
                {
                    if (TryOf(new Vector2Int(x, y), layer, areas, seed, focus, isStill ? 0f : time, isStill, share, out var piece))
                    {
                        into.Add(piece);
                    }
                }
            }
        }

        private static bool TryOf(Vector2Int cell, in LayerNumbers layer, LayerCoverage areas, uint seed, Vector2 focus, float time,
            bool isStill, float share, out DriftingPiece piece)
        {
            const float Spread = 1f - 2f * Margin;
            const float FullTurn = Mathf.PI * 2f;
            piece = default;
            var salt = unchecked((int)(seed * SaltsPerSeed));
            var place = new Vector2(
                cell.x + Margin + Spread * Share(cell, salt, SideSalt), cell.y + Margin + Spread * Share(cell, salt, DepthSalt)) * layer.FloatCell;
            var area = Mathf.Max(0, areas.AreaAt(place.x));
            var chance = layer.FloatChance[Mathf.Min(area, layer.FloatChance.Length - 1)];
            if (Share(cell, salt, KeepSalt) >= chance || Share(cell, salt, ShareSalt) >= share)
            {
                return false;
            }

            var rate = SlowestRate + RateSpread * Share(cell, salt, RateSalt);
            var drift = isStill
                ? 0f
                : layer.MaxDriftSpeed * SpeedShare / rate * Mathf.Sin(time * rate + FullTurn * Share(cell, salt, PhaseSalt));
            var heading = FullTurn * Share(cell, salt, HeadingSalt);
            var turn = isStill ? 0f : Turn * Mathf.Sin(time * TurnRate + FullTurn * Share(cell, salt, TurnSalt));
            piece = new DriftingPiece
            {
                Cell = cell,
                Area = area,
                Position = ParallaxMath.Anchored(place, focus, layer.Parallax) + new Vector2(Mathf.Cos(heading), Mathf.Sin(heading)) * drift,
                Height = Mathf.Lerp(layer.MinHeight, layer.MaxHeight, Share(cell, salt, HeightSalt)),
                Tilt = ((Share(cell, salt, TiltSalt) - 0.5f) * TiltSpread + turn) * Mathf.Rad2Deg,
                ArtShare = Share(cell, salt, ArtSalt)
            };
            return true;
        }

        private static float Share(Vector2Int cell, int salt, int number)
        {
            return StableHash.Share(cell.x, cell.y, salt + number);
        }
    }
}
