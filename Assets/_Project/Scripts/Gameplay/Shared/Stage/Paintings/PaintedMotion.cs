using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>Which moving pieces of a painting show right now.</summary>
    public static class PaintedMotion
    {
        /// <summary>More at once only confuses the eye.</summary>
        public const int MostMoving = 6;

        /// <param name="moves">False = the first picture, lit.</param>
        public static bool IsShown(PaintedPiece piece, float time, bool moves, bool blinks)
        {
            if (piece.FrameCount > 1)
            {
                var frame = moves ? Mathf.FloorToInt(Mathf.Repeat(time, piece.FrameSeconds) / piece.FrameSeconds * piece.FrameCount) : 0;
                if (frame != piece.Frame)
                {
                    return false;
                }
            }

            return piece.BlinkSeconds <= 0f || !moves || !blinks ||
                Mathf.Repeat(time, piece.BlinkSeconds) <= Mathf.Min(1f, piece.BlinkSeconds / 2f);
        }

        /// <summary>True for the few nearest to the middle of the screen.</summary>
        /// <param name="distances">Of every moving item; infinity when out of sight.</param>
        public static bool IsAmongNearest(IReadOnlyList<float> distances, int index)
        {
            if (float.IsPositiveInfinity(distances[index]))
            {
                return false;
            }

            var nearer = 0;
            for (var i = 0; i < distances.Count; i++)
            {
                nearer += distances[i] < distances[index] || (distances[i] == distances[index] && i < index) ? 1 : 0;
            }

            return nearer < MostMoving;
        }
    }
}
