using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Paints sheets, stars, clouds and dust across the whole screen.</summary>
    public sealed class SkyPainter
    {
        private const float StarSize = 0.023f;
        private const float BigStarShare = 0.12f;
        private const float BigStarLength = 0.083f;
        private const float DustTilt = 0.57f;
        private const float DustTiltSpread = 0.15f;
        // Below this an extra layer costs time and shows nothing.
        private const float MinAlpha = 0.004f;
        private static readonly Color s_star = new Color32(221, 228, 255, 255);

        private readonly ScatterTile _stars = new ScatterTile(190, 9.5f, Vector2.zero, Vector2.zero, 0.5f, 1f, 1);
        private readonly ScatterTile _clouds =
            new ScatterTile(30, 15.2f, new Vector2(2.5f, 0.3f), new Vector2(6.4f, 1f), 0.35f, 0.65f, 2);
        private readonly ScatterTile _streaks =
            new ScatterTile(7, 9.5f, new Vector2(2.4f, 0.31f), new Vector2(4.3f, 0.69f), 0.6f, 0.6f, 3);
        private readonly ScatterTile _specks =
            new ScatterTile(70, 9.5f, new Vector2(0.03f, 0.03f), new Vector2(0.12f, 0.12f), 1f, 1f, 4);

        private ShapeBatch _batch;
        private Vector3 _center;
        private Vector2 _half;

        /// <param name="center">World point in the middle of the screen, at the depth to paint at.</param>
        public void Begin(ShapeBatch batch, Vector3 center, Vector2 halfView)
        {
            _batch = batch;
            _center = center;
            _half = halfView;
        }

        public void Sheet(Color top, Color bottom, float alpha)
        {
            if (alpha > MinAlpha)
            {
                top.a = alpha;
                bottom.a = alpha;
                _batch.AddSheet(_center, _half, top, bottom);
            }
        }

        public void Vignette(Color color, float alpha, float clearShare)
        {
            if (alpha > MinAlpha)
            {
                color.a = alpha;
                _batch.AddVignette(_center, _half, _half.y * clearShare, _half.magnitude, color);
            }
        }

        /// <param name="scroll">How far the layer has moved, u on screen.</param>
        public void Stars(Vector2 scroll, float alpha)
        {
            if (alpha <= MinAlpha)
            {
                return;
            }

            for (var tile = new TileWalk(_stars.Size, scroll, _half, 0f); tile.Next();)
            {
                for (var i = 0; i < _stars.Count; i++)
                {
                    ref readonly var star = ref _stars[i];
                    var place = tile.Origin + star.Position;
                    if (IsOutside(place, Vector2.zero))
                    {
                        continue;
                    }

                    var color = s_star;
                    var isBig = star.Share < BigStarShare;
                    color.a = alpha * (isBig ? 1f : star.Alpha);
                    if (isBig)
                    {
                        _batch.AddLine(At(place, -BigStarLength / 2f, 0f), At(place, BigStarLength / 2f, 0f), StarSize, color);
                        _batch.AddLine(At(place, 0f, -BigStarLength / 2f), At(place, 0f, BigStarLength / 2f), StarSize, color);
                    }
                    else
                    {
                        _batch.AddSquare(At(place, 0f, 0f), StarSize, color);
                    }
                }
            }
        }

        public void Clouds(Vector2 scroll, Color color, float alpha)
        {
            Spots(_clouds, scroll, 1f, color, alpha, Vector2.zero, 0f, 0f);
        }

        /// <param name="scale">Nearer dust is larger.</param>
        /// <param name="hole">Middle of a circle left clear, u on screen from the middle; radius 0 = none.</param>
        public void Dust(Vector2 scroll, float scale, Color color, float alpha, Vector2 hole, float holeRadius)
        {
            Spots(_streaks, scroll, scale, color, alpha, hole, holeRadius, DustTilt);
            Spots(_specks, scroll, scale, color, alpha, hole, holeRadius, 0f);
        }

        private void Spots(
            ScatterTile spots, Vector2 scroll, float scale, Color color, float alpha, Vector2 hole, float holeRadius, float tilt)
        {
            if (alpha <= MinAlpha)
            {
                return;
            }

            for (var tile = new TileWalk(spots.Size * scale, scroll, _half, spots.Reach * scale); tile.Next();)
            {
                for (var i = 0; i < spots.Count; i++)
                {
                    ref readonly var spot = ref spots[i];
                    var place = tile.Origin + spot.Position * scale;
                    var radii = spot.Radii * scale;
                    if (IsOutside(place, radii))
                    {
                        continue;
                    }

                    color.a = alpha * spot.Alpha;
                    if (holeRadius > 0f)
                    {
                        // Measured to the edge of the spot, so a long streak never reaches in.
                        color.a *= Mathf.Clamp01((place - hole).magnitude / holeRadius - 1f - radii.x / holeRadius);
                    }

                    if (color.a > MinAlpha)
                    {
                        _batch.AddSoftEllipse(At(place, 0f, 0f), radii, tilt == 0f ? 0f : tilt + (spot.Share - 0.5f) * DustTiltSpread, color);
                    }
                }
            }
        }

        private bool IsOutside(Vector2 place, Vector2 radii)
        {
            var reach = Mathf.Max(radii.x, radii.y);
            return Mathf.Abs(place.x) > _half.x + reach || Mathf.Abs(place.y) > _half.y + reach;
        }

        private Vector3 At(Vector2 place, float right, float up)
        {
            return _center + IsoView.Right * (place.x + right) + IsoView.Up * (place.y + up);
        }

        /// <summary>Walks over the copies of a tile that touch the screen.</summary>
        private struct TileWalk
        {
            private readonly float _size;
            private readonly Vector2 _start;
            private readonly Vector2Int _count;
            private int _index;

            public TileWalk(float size, Vector2 scroll, Vector2 half, float reach)
            {
                _size = size;
                var low = -half - new Vector2(reach, reach);
                _start = new Vector2(
                    low.x - Mathf.Repeat(low.x + scroll.x, size), low.y - Mathf.Repeat(low.y + scroll.y, size));
                _count = Vector2Int.CeilToInt((half + new Vector2(reach, reach) - _start) / size);
                _index = -1;
            }

            /// <summary>Lower left corner of the copy, u on screen from the middle.</summary>
            public Vector2 Origin => _start + new Vector2(_index % _count.x, _index / _count.x) * _size;

            public bool Next()
            {
                return ++_index < _count.x * _count.y;
            }
        }
    }
}
