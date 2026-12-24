using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Short-lived specks: sparks, shards, puffs, thruster smoke. A fixed block of memory; when it is full
    /// the oldest speck makes room.
    /// </summary>
    public sealed class SparkField
    {
        public const int Capacity = 512;

        // Consecutive specks turn by the golden angle, which spreads any number of them evenly.
        private const float GoldenAngle = 2.39996323f;

        private readonly Spark[] _sparks = new Spark[Capacity];
        private int _next;
        private int _emitted;

        private struct Spark
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public Color Color;
            public float Size;
            public float Seconds;
            public float Left;
        }

        public int AliveCount
        {
            get
            {
                var alive = 0;
                for (var i = 0; i < Capacity; i++)
                {
                    alive += _sparks[i].Left > 0f ? 1 : 0;
                }
                return alive;
            }
        }

        public void Emit(Vector3 position, Vector3 velocity, float size, float seconds, Color color)
        {
            if (seconds <= 0f)
            {
                return;
            }
            _sparks[_next] = new Spark
            {
                Position = position, Velocity = velocity, Size = size, Seconds = seconds, Left = seconds, Color = color
            };
            _next = (_next + 1) % Capacity;
            _emitted++;
        }

        /// <summary>Specks flying apart along the plane from one point.</summary>
        public void Burst(Vector3 position, int count, float speed, float size, float seconds, Color color)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = _emitted * GoldenAngle;
                // Four speeds, so the burst fills its circle instead of drawing a ring.
                var pace = speed * (0.4f + 0.2f * (i % 4));
                Emit(position, new Vector3(Mathf.Cos(angle), 0.2f, Mathf.Sin(angle)) * pace, size, seconds, color);
            }
        }

        /// <summary>Specks thrown one way within a narrow fan.</summary>
        public void Spray(Vector3 position, Vector2 direction, int count, float speed, float size, float seconds, Color color)
        {
            const float FanStep = 0.16f;
            var middle = Mathf.Atan2(direction.y, direction.x);
            for (var i = 0; i < count; i++)
            {
                var angle = middle + (i - (count - 1) / 2f) * FanStep;
                var pace = speed * (0.7f + 0.2f * (i % 3));
                Emit(position, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * pace, size, seconds, color);
            }
        }

        public void Step(float deltaTime)
        {
            for (var i = 0; i < Capacity; i++)
            {
                if (_sparks[i].Left > 0f)
                {
                    _sparks[i].Left -= deltaTime;
                    _sparks[i].Position += _sparks[i].Velocity * deltaTime;
                }
            }
        }

        public void Draw(ShapeBatch shapes)
        {
            for (var i = 0; i < Capacity; i++)
            {
                if (_sparks[i].Left <= 0f)
                {
                    continue;
                }
                var life = _sparks[i].Left / _sparks[i].Seconds;
                var color = _sparks[i].Color;
                color.a *= life;
                shapes.AddSquare(_sparks[i].Position, _sparks[i].Size * (0.4f + 0.6f * life), color);
            }
        }

        public void Clear()
        {
            for (var i = 0; i < Capacity; i++)
            {
                _sparks[i].Left = 0f;
            }
        }
    }
}
