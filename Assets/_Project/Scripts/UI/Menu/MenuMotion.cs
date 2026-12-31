using System;
using UnityEngine;

namespace Novent.UI.Menu
{
    /// <summary>GD-200 desktop timing and positions in the 1920 × 1080 menu artwork.</summary>
    public sealed class MenuMotion
    {
        public const int ParticleCount = 60;
        public const int SparkCount = 14;
        private const float TankLeft = 1158f;
        private const float TankBottom = 776f;
        private const float TankHeight = 376f;
        private static readonly Vector3[] s_outlets =
        {
            new(1122, 397, 215), new(1028, 454, 270), new(1150, 424, 200), new(1478, 418, 340),
            new(1823, 436, 250), new(1822, 470, 250), new(1094, 520, 180), new(1146, 800, 160)
        };

        private readonly System.Random _random;
        private readonly (float X, float Y, float Speed, float Radius, float Phase)[] _particles = new (float, float, float, float, float)[ParticleCount];
        private readonly (Vector2 Velocity, float Life)[] _sparks = new (Vector2, float)[SparkCount];
        private float _nextSpark;
        private float _sparkStart = float.NegativeInfinity;

        public MenuMotion(int seed)
        {
            _random = new System.Random(seed);
            for (var i = 0; i < _particles.Length; i++)
            {
                _particles[i] = (Random(), Random(), 14 + 30 * Random(), 1.2f + 2.6f * Random(), 6.3f * Random());
            }
            _nextSpark = SparkDelay(Random());
        }

        public float Time { get; private set; }
        public bool IsStill { get; private set; }
        public Vector2 SparkOrigin { get; private set; }
        public Vector2 SparkForward { get; private set; }
        public float SparkLength { get; private set; }
        public float SparkAge => Time - _sparkStart;

        public static Rect ArtBounds(Vector2 viewport)
        {
            var art = new Vector2(MenuCanvas.Width, MenuCanvas.Height);
            var scale = Mathf.Max(viewport.x / art.x, viewport.y / art.y);
            var size = art * scale;
            return new Rect(viewport.x - size.x, (viewport.y - size.y) * 0.6f, size.x, size.y);
        }

        public static float SparkDelay(float unit) => 4 + 5 * unit;

        public static float Flicker(int index, float time)
        {
            return (Mathf.Sin(time * 2.3f + index * 1.7f) + Mathf.Sin(time * 3.9f + index * 4.1f)
                + Mathf.Sin(time * 7.1f + index * 2.9f)) / 3f;
        }

        public float CoreAlpha => IsStill ? 0.12f : 0.15f + 0.12f * Flicker(0, Time * 0.6f);

        public float LightAlpha(int index)
        {
            if (IsStill)
            {
                return 0;
            }
            return index == 0 ? 0.18f + 0.17f * Flicker(1, Time)
                : Mathf.Clamp((Flicker(index, Time * 0.7f) - 0.45f) * 2.5f, 0, 0.8f);
        }

        public (Vector2 Offset, float Angle) Drift(int index, bool isDistant)
        {
            if (IsStill)
            {
                return (Vector2.zero, 0);
            }
            if (isDistant)
            {
                return (new Vector2(14 * Mathf.Sin(Time * 0.37f + index * 2), 10 * Mathf.Sin(Time * 0.53f + index)),
                    0.17f * Mathf.Sin(Time * (7 + index) + index));
            }
            return (new Vector2(5 * Mathf.Sin(Time * 0.6f + index * 2.1f), 8 * Mathf.Sin(Time * 0.9f + index * 2.4f)),
                0.15f * Mathf.Sin(Time * (3.2f + 0.5f * index) + index * 1.9f));
        }

        public void Step(float seconds, bool isStill)
        {
            IsStill = isStill;
            if (isStill)
            {
                return;
            }
            Time += seconds;
            while (Time >= _nextSpark)
            {
                _sparkStart = _nextSpark;
                _nextSpark += SparkDelay(Random());
                var outlet = s_outlets[(int)(Random() * s_outlets.Length)];
                SparkOrigin = new Vector2(outlet.x, outlet.y);
                SparkForward = Direction(outlet.z);
                SparkLength = (25 + 15 * Random()) / 3f;
                for (var i = 0; i < _sparks.Length; i++)
                {
                    var direction = Direction(outlet.z + 70 * (Random() - 0.5f));
                    var velocity = direction * (90 + 260 * Random()) - Vector2.up * 80;
                    _sparks[i] = (velocity, 0.25f + 0.3f * Random());
                }
            }
        }

        public (Vector2 Position, Vector2 Size, float Alpha, bool IsStreak) Particle(int index)
        {
            var particle = _particles[index];
            var isStreak = index % 3 == 0;
            var rise = Mathf.Repeat(particle.Y + Time * particle.Speed * (isStreak ? 2 : 1) / TankHeight, 1);
            var position = new Vector2(TankLeft + 14 + particle.X * 280 + (isStreak ? 3 : 9) * Mathf.Sin(Time * 1.3f + particle.Phase),
                TankBottom - rise * TankHeight);
            if (isStreak)
            {
                var size = new Vector2(particle.Radius > 2.5f ? 4 : 3, Mathf.Min(TankBottom - position.y, 30 + 40 * particle.Phase / 6.3f));
                var alpha = rise < 0.6f && !IsStill ? 0.6f * Mathf.Min(1f, Mathf.Min(rise * 10, (0.6f - rise) * 5)) : 0;
                return (position, size, alpha, true);
            }
            return (position, Vector2.one * particle.Radius * 1.8f, IsStill ? 0 : 0.75f * Mathf.Sin(Mathf.PI * rise), false);
        }

        public (Vector2 Position, Vector2 Tail, float Alpha) Spark(int index)
        {
            var age = SparkAge;
            var (velocity, life) = _sparks[index];
            if (IsStill || age >= life)
            {
                return default;
            }
            var position = SparkOrigin + velocity * age + Vector2.up * (300 * age * age);
            return (position, position - (velocity + Vector2.up * (600 * age)) * 0.03f, 1 - age / life);
        }

        private float Random() => (float)_random.NextDouble();

        private static Vector2 Direction(float degrees)
        {
            var angle = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
        }
    }
}
