using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A handful of animals crossing the picture once. Places are u on screen from its middle.</summary>
    public sealed class DeepSchool
    {
        public const int MostBodies = 9;

        private const float WaveRate = 0.55f;
        private const float WaveHeight = 0.5f;
        private const float ScatterRise = 0.3f;
        private const float ScatterFall = 1.7f;
        private const float ScatterReach = 1.4f;
        private const float NeverScattered = 100f;

        private readonly Vector3[] _bodies = new Vector3[MostBodies];
        private float _age;
        private float _sinceScatter = NeverScattered;

        /// <summary>Which DeepSwimmer it is.</summary>
        public int Kind { get; private set; }

        public string SpeciesId { get; private set; }

        public int Count { get; private set; }

        public float Size { get; private set; }

        public float Speed { get; private set; }

        /// <summary>Half the way it swims: enough to come from and leave to beyond the picture.</summary>
        public float HalfWay { get; private set; }

        public bool IsRight { get; private set; }

        /// <summary>Clearer than the others, so nobody misses the first.</summary>
        public bool IsFirst { get; private set; }

        public Vector2 BornAt { get; private set; }

        public float Row { get; private set; }

        /// <summary>Of its way up and down.</summary>
        public float Phase { get; private set; }

        /// <summary>The way every school takes: straight across, softly up and down.</summary>
        public static float WaveAt(float along, float phase)
        {
            return Mathf.Sin(along * WaveRate + phase) * WaveHeight;
        }

        public void Begin(int kind, string speciesId, int count, float size, float speed, float halfWay, float row, Vector2 focus,
            bool isFirst, DrawnShares random)
        {
            Kind = kind;
            SpeciesId = speciesId;
            Count = Mathf.Clamp(count, 1, MostBodies);
            Size = size;
            Speed = speed;
            HalfWay = halfWay;
            Row = row;
            BornAt = focus;
            IsFirst = isFirst;
            IsRight = random.Next() < 0.5f;
            Phase = random.Next() * Mathf.PI * 2f;
            _age = 0f;
            _sinceScatter = NeverScattered;
            for (var i = 0; i < Count; i++)
            {
                // Delay in u, offset in u, phase of its beat.
                _bodies[i] = new Vector3(
                    i * size * (0.9f + 0.5f * random.Next()), (random.Next() - 0.5f) * size * 1.2f, random.Next() * Mathf.PI * 2f);
            }
        }

        public void Step(float deltaTime)
        {
            _age += deltaTime;
            _sinceScatter += deltaTime;
        }

        public void Scatter()
        {
            _sinceScatter = 0f;
        }

        public bool IsOver(Vector2 focus)
        {
            return Speed * _age - _bodies[Count - 1].x >= 2f * HalfWay || (BornAt - focus).magnitude >= 2f * HalfWay;
        }

        public float BeatOf(int body)
        {
            return _bodies[body].z;
        }

        /// <param name="origin">Where the middle of its way shows now.</param>
        public Vector2 PlaceOf(int body, Vector2 origin)
        {
            var along = Speed * _age - HalfWay - _bodies[body].x;
            var fled = _sinceScatter < ScatterRise
                ? _sinceScatter / ScatterRise
                : Mathf.Max(0f, 1f - (_sinceScatter - ScatterRise) / ScatterFall);
            var way = new Vector2(Mathf.Cos(_bodies[body].z), Mathf.Sin(_bodies[body].z)) * (fled * ScatterReach);
            return origin + way + new Vector2(IsRight ? along : -along, Row + WaveAt(along, Phase) + _bodies[body].y);
        }
    }
}
