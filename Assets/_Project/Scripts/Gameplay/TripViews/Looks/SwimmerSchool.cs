using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A handful of animals crossing one cell of a deep layer over and over, worked out from the cell alone.</summary>
    public readonly struct SwimmerSchool
    {
        public const int MaxCount = 7;

        private const int MinCount = 4;
        private const int SaltsPerLayer = 64;
        private const int BodySalt = 16;
        private const float Margin = 0.2f;
        // Share of the cell crossed before starting over, and how quickly it fades at both ends.
        private const float Crossing = 0.7f;
        private const float FadeGain = 6f;
        private static readonly Vector2 s_spread = new Vector2(3.6f, 1.6f);

        private readonly int _column;
        private readonly int _row;
        private readonly int _salt;
        private readonly float _share;
        private readonly float _cellSize;

        private SwimmerSchool(int column, int row, int salt, float share, float cellSize)
        {
            _column = column;
            _row = row;
            _salt = salt;
            _share = share;
            _cellSize = cellSize;
        }

        /// <summary>Middle of its way, in the layer.</summary>
        public Vector2 Place => new Vector2(_column + Margin + (1f - 2f * Margin) * Share(0), _row + Margin + (1f - 2f * Margin) * Share(1)) * _cellSize;

        public bool IsRight => Share(2) >= 0.5f;

        public int Count => MinCount + (int)(Share(3) * (MaxCount - MinCount + 1));

        /// <summary>0–1, picks the species.</summary>
        public float SpeciesShare => Share(4);

        /// <summary>u across the screen from Place.</summary>
        public float Travelled => (_share - 0.5f) * _cellSize * Crossing * (IsRight ? 1f : -1f);

        /// <summary>0–1.</summary>
        public float Clarity => Mathf.Min(1f, Mathf.Min(_share, 1f - _share) * FadeGain);

        public static SwimmerSchool Of(int layer, int column, int row, float time, float cellSize, Vector2 speed)
        {
            var salt = layer * SaltsPerLayer;
            var pace = Mathf.Lerp(speed.x, speed.y, StableHash.Share(column, row, salt + 5));
            var share = Mathf.Repeat(StableHash.Share(column, row, salt + 6) + time * pace / cellSize, 1f);
            return new SwimmerSchool(column, row, salt, share, cellSize);
        }

        /// <summary>u on screen from the middle of the school; spread evenly from side to side.</summary>
        public Vector2 Body(int index)
        {
            var salt = BodySalt + index * 2;
            return new Vector2((index + Share(salt)) / Count - 0.5f, Share(salt + 1) - 0.5f) * s_spread;
        }

        private float Share(int salt)
        {
            return StableHash.Share(_column, _row, _salt + salt);
        }
    }
}
