using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>ShadowVisualProfile of the map file: a shadow on something far below gets smaller, softer and weaker.</summary>
    public struct DropShadowNumbers
    {
        public float MaxDepth;
        public float SizeFloor;
        public float SizeDivisor;
        public float AlphaFloor;
        public float AlphaBase;
        public float AlphaDivisor;
        public float Strength;
        public float BlurBase;
        public float BlurPerUnit;
        public float ShipLookDistance;
        public float HeightGain;

        /// <summary>A shadow moves from one thing below to the next within this time.</summary>
        public float BlendSeconds;

        /// <summary>u the shadow moves sideways for every u of depth.</summary>
        public Vector2 OffsetPerDepth;

        public bool Reaches(float depth)
        {
            return depth >= 0f && depth <= MaxDepth;
        }

        /// <summary>Share of the caster's width.</summary>
        public float SizeAt(float depth)
        {
            return Mathf.Max(SizeFloor, 1f - depth / SizeDivisor);
        }

        public float AlphaAt(float depth)
        {
            return Mathf.Min(1f, Mathf.Max(AlphaFloor, AlphaBase * (1f - depth / AlphaDivisor)) * Strength);
        }

        public float LookDepth(float depth, float height, bool isHull)
        {
            return Mathf.Clamp((isHull ? ShipLookDistance : depth) + height * HeightGain, 0f, MaxDepth);
        }

        public float BlurAt(float depth) => BlurBase + BlurPerUnit * depth;

        public Vector2 SpotUnder(Vector2 place, float depth)
        {
            return place + OffsetPerDepth * depth;
        }
    }
}
