using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The small correction a resting suit makes now and then: four dots blown to one side.</summary>
    public readonly struct IdlePuff
    {
        public const int Dots = 4;

        private const int StartSalt = 1;
        private const int AngleSalt = 2;
        private const float Delay = 0.5f;
        private const float Start = 0.22f;
        private const float Reach = 0.18f;
        private const float ReachPerDot = 0.09f;
        private const float Flatness = 0.7f;
        private const float FadePerDot = 0.18f;
        private const float DotRadius = 0.025f;
        private const float DotGrowth = 0.03f;

        private readonly float _share;
        private readonly Vector2 _way;

        private IdlePuff(float share, float angle)
        {
            _share = share;
            _way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * Flatness);
        }

        /// <param name="seed">Of the player, so a crew does not puff as one.</param>
        public static bool TryOf(float time, int seed, float period, float seconds, out IdlePuff puff)
        {
            var beat = Mathf.FloorToInt(time / period);
            var share = (time - beat * period - Delay - StableHash.Share(seed, beat, StartSalt)) / seconds;
            puff = new IdlePuff(share, StableHash.Share(seed, beat, AngleSalt) * Mathf.PI * 2f);
            return share >= 0f && share < 1f;
        }

        /// <summary>u on screen from the suit.</summary>
        public Vector2 Offset(int dot)
        {
            return _way * (Start + _share * (Reach + dot * ReachPerDot));
        }

        /// <summary>0–1.</summary>
        public float Alpha(int dot)
        {
            return (1f - _share) * (1f - FadePerDot * dot);
        }

        public float Radius(int dot)
        {
            return DotRadius + _share * DotGrowth * (dot + 1);
        }
    }
}
