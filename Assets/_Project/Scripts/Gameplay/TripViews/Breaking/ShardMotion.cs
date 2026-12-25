using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How one shard has moved at an age: it bursts out, then drifts and fades.</summary>
    public readonly struct ShardMotion
    {
        private ShardMotion(float distance, float turn, float scale, float alpha)
        {
            Distance = distance;
            Turn = turn;
            Scale = scale;
            Alpha = alpha;
        }

        /// <summary>u from its place in the whole.</summary>
        public float Distance { get; }

        /// <summary>Radians.</summary>
        public float Turn { get; }

        public float Scale { get; }

        public float Alpha { get; }

        public static ShardMotion At(float age, float burst, float drift, float spin, NodeBreakNumbers numbers, bool isCalm)
        {
            if (isCalm)
            {
                return new ShardMotion(0f, 0f, 1f, Mathf.Clamp01(1f - age / numbers.CalmLifeSeconds));
            }

            var left = 1f - Mathf.Clamp01(age / numbers.BurstSeconds);
            return new ShardMotion(
                burst * (1f - left * left * left) + drift * Mathf.Max(0f, age - numbers.BurstSeconds),
                spin * age,
                Mathf.Lerp(1f, numbers.EndScale, age / numbers.LifeSeconds),
                Mathf.Clamp01((numbers.LifeSeconds - age) / (numbers.LifeSeconds - numbers.FadeStartSeconds)));
        }
    }
}
