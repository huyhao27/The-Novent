using Novent.Core.Rng;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Cuts a picture frame into pieces that fit together: every spot belongs to the nearest of a few
    /// scattered centers.
    /// </summary>
    public sealed class ShardCutter
    {
        /// <summary>A piece never has more corners than this.</summary>
        public const int MaxCorners = 16;

        public const int MaxPieces = 16;

        private readonly Vector2[] _centers = new Vector2[MaxPieces];
        private readonly Vector2[] _spare = new Vector2[MaxCorners];

        public Vector2 CenterOf(int piece)
        {
            return _centers[piece];
        }

        /// <summary>Scatters the centers: a ring of them and one in the middle. The frame is centered on zero.</summary>
        public void Scatter(int pieces, Vector2 size, SeededRandom random)
        {
            for (var i = 0; i < pieces; i++)
            {
                var angle = i / (pieces - 1f) * Mathf.PI * 2f + random.Range(-0.3f, 0.3f);
                var reach = i == pieces - 1 ? 0.08f : random.Range(0.42f, 0.62f);
                _centers[i] = Vector2.Scale(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), size) * (reach / 2f);
            }
        }

        /// <summary>Writes the corners of one piece, relative to its center; returns how many.</summary>
        public int Cut(int piece, int pieces, Vector2 size, Vector2[] corners)
        {
            var half = size / 2f;
            corners[0] = -half;
            corners[1] = new Vector2(half.x, -half.y);
            corners[2] = half;
            corners[3] = new Vector2(-half.x, half.y);
            var count = 4;
            var center = _centers[piece];
            for (var other = 0; other < pieces && count > 0; other++)
            {
                if (other != piece)
                {
                    var normal = _centers[other] - center;
                    var limit = Vector2.Dot(normal, (_centers[other] + center) / 2f);
                    count = CutHalf(corners, count, normal, limit);
                }
            }

            for (var i = 0; i < count; i++)
            {
                corners[i] -= center;
            }

            return count;
        }

        // Keeps the side of the line that lies against the normal.
        private int CutHalf(Vector2[] corners, int count, Vector2 normal, float limit)
        {
            var kept = 0;
            for (var i = 0; i < count; i++)
            {
                var from = corners[i];
                var to = corners[(i + 1) % count];
                var a = Vector2.Dot(from, normal) - limit;
                var b = Vector2.Dot(to, normal) - limit;
                if (a <= 0f)
                {
                    _spare[kept++] = from;
                }

                if (a <= 0f != b <= 0f)
                {
                    _spare[kept++] = Vector2.Lerp(from, to, a / (a - b));
                }
            }

            System.Array.Copy(_spare, corners, kept);
            return kept;
        }
    }
}
