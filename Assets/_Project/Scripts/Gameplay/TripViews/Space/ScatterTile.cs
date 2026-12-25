using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A square of scattered spots repeated over the whole screen: stars, clouds or dust.</summary>
    public sealed class ScatterTile
    {
        private readonly Spot[] _spots;

        /// <param name="minRadii">Half width and height of the smallest spot, u.</param>
        public ScatterTile(int count, float size, Vector2 minRadii, Vector2 maxRadii, float minAlpha, float maxAlpha, int salt)
        {
            Size = size;
            Reach = Mathf.Max(maxRadii.x, maxRadii.y);
            _spots = new Spot[count];
            for (var i = 0; i < count; i++)
            {
                _spots[i] = new Spot
                {
                    Position = new Vector2(StableHash.Share(i, 0, salt), StableHash.Share(i, 1, salt)) * size,
                    Radii = new Vector2(
                        Mathf.Lerp(minRadii.x, maxRadii.x, StableHash.Share(i, 2, salt)),
                        Mathf.Lerp(minRadii.y, maxRadii.y, StableHash.Share(i, 3, salt))),
                    Alpha = Mathf.Lerp(minAlpha, maxAlpha, StableHash.Share(i, 4, salt)),
                    Share = StableHash.Share(i, 5, salt)
                };
            }
        }

        /// <summary>u on screen.</summary>
        public float Size { get; }

        /// <summary>How far a spot may stick out of the tile, u.</summary>
        public float Reach { get; }

        public int Count => _spots.Length;

        public ref readonly Spot this[int index] => ref _spots[index];

        public struct Spot
        {
            public Vector2 Position;
            public Vector2 Radii;
            public float Alpha;

            /// <summary>0–1, for whatever else tells spots apart.</summary>
            public float Share;
        }
    }
}
