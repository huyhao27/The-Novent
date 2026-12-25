using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>One picture of a background layer, worked out from its cell alone.</summary>
    public readonly struct ParallaxPiece
    {
        private const int KeepSalt = 1;
        private const int SideSalt = 2;
        private const int DepthSalt = 3;
        private const int HeightSalt = 4;
        private const int ScaleSalt = 5;
        private const int ArtSalt = 6;
        private const int PhaseSalt = 7;
        private const int NightSalt = 8;
        private const int SaltsPerLayer = 16;

        private ParallaxPiece(Vector2 position, float height, float scale, float artShare, float phase)
        {
            Position = position;
            Height = height;
            Scale = scale;
            ArtShare = artShare;
            Phase = phase;
        }

        /// <summary>Place in the layer, which has its own origin.</summary>
        public Vector2 Position { get; }

        public float Height { get; }

        public float Scale { get; }

        public float ArtShare { get; }

        public float Phase { get; }

        /// <summary>False when the cell stays empty.</summary>
        /// <param name="cellSize">u; smaller than the layer's own when the map asks for more cover.</param>
        /// <param name="density">Chance that a cell holds a piece.</param>
        /// <param name="keep">Share of the pieces that is shown at all, for the night.</param>
        public static bool TryOf(
            in DepthLayer layer, in LayerNumbers numbers, int layerIndex, Vector2Int cell, float cellSize, float density,
            float keep, out ParallaxPiece piece)
        {
            var salt = layerIndex * SaltsPerLayer;
            piece = default;
            if (Share(cell, salt + KeepSalt) >= density || Share(cell, salt + NightSalt) >= keep)
            {
                return false;
            }

            var inCell = new Vector2(Share(cell, salt + SideSalt), Share(cell, salt + DepthSalt));
            piece = new ParallaxPiece(
                (cell + inCell) * cellSize,
                Mathf.Lerp(numbers.MinHeight, numbers.MaxHeight, Share(cell, salt + HeightSalt)),
                Mathf.Lerp(layer.MinScale, layer.MaxScale, Share(cell, salt + ScaleSalt)),
                Share(cell, salt + ArtSalt),
                Share(cell, salt + PhaseSalt));
            return true;
        }

        private static float Share(Vector2Int cell, int salt)
        {
            return StableHash.Share(cell.x, cell.y, salt);
        }
    }
}
