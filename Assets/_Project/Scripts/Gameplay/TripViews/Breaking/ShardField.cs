using Novent.Core.Rng;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Shards and crumbs of mined out nodes. Only looks. Memory is fixed; past the limit of the table the
    /// oldest shard goes.
    /// </summary>
    public sealed class ShardField
    {
        private const int CrumbsPerShard = 2;
        private const float AwayShare = 0.45f;
        private const float MaxSpin = 0.5f;
        private const float CrumbSize = 0.075f;
        private const float InkWidth = 0.03f;
        private const float ShadeSpread = 0.25f;

        private readonly NodeBreakNumbers _numbers;
        private readonly ShardCutter _cutter = new();
        private readonly ScreenPen _pen = new();
        private readonly Vector2[] _corners = new Vector2[ShardCutter.MaxCorners];
        private readonly Shard[] _shards;
        private readonly Shard[] _crumbs;
        private int _nextShard;
        private int _nextCrumb;

        public ShardField(NodeBreakNumbers numbers)
        {
            _numbers = numbers;
            _shards = Reserve(numbers.MaxShards);
            _crumbs = Reserve(numbers.MaxShards * CrumbsPerShard);
        }

        public int ShardCount => CountOf(_shards);

        public int CrumbCount => CountOf(_crumbs);

        /// <param name="seed">Of the node, so it breaks the same way on every machine.</param>
        /// <param name="middle">Middle of its picture.</param>
        /// <param name="size">Of its picture, u.</param>
        /// <param name="away">Direction on screen away from whoever broke it; zero = none.</param>
        public void Break(int seed, Vector3 middle, Vector2 size, Vector2 away, Color color)
        {
            var random = new SeededRandom(seed);
            var pieces = Mathf.Min(ShardCutter.MaxPieces, random.Range(_numbers.ShardsMin, _numbers.ShardsMax + 1));
            _cutter.Scatter(pieces, size, random);
            for (var i = 0; i < pieces; i++)
            {
                ref var shard = ref _shards[_nextShard];
                _nextShard = (_nextShard + 1) % _shards.Length;
                shard.CornerCount = _cutter.Cut(i, pieces, size, shard.Corners);
                Launch(ref shard, middle, _cutter.CenterOf(i), away, color, random);
            }

            var crumbs = random.Range(_numbers.CrumbsMin, _numbers.CrumbsMax + 1);
            for (var i = 0; i < crumbs; i++)
            {
                ref var crumb = ref _crumbs[_nextCrumb];
                _nextCrumb = (_nextCrumb + 1) % _crumbs.Length;
                var place = ScreenPen.Way(random.Range(0f, ScreenPen.FullTurn)) * (random.Range(0.1f, 0.5f) / 2f);
                var half = CrumbSize * size.x * random.Range(0.35f, 0.65f);
                crumb.Corners[0] = new Vector2(-half, -half);
                crumb.Corners[1] = new Vector2(half, -half * 0.7f);
                crumb.Corners[2] = new Vector2(half * 0.6f, half);
                crumb.Corners[3] = new Vector2(-half, half * 0.8f);
                crumb.CornerCount = 4;
                Launch(ref crumb, middle, Vector2.Scale(place, size), away, color, random);
            }
        }

        public void Step(float deltaTime, bool isCalm)
        {
            var life = isCalm ? _numbers.CalmLifeSeconds : _numbers.LifeSeconds;
            Age(_shards, deltaTime, life);
            Age(_crumbs, deltaTime, life);
        }

        public void Draw(ShapeBatch batch, bool isCalm, bool hasFlash)
        {
            DrawAll(_crumbs, batch, isCalm, hasFlash);
            DrawAll(_shards, batch, isCalm, hasFlash);
        }

        public void Clear()
        {
            Kill(_shards);
            Kill(_crumbs);
        }

        private static Shard[] Reserve(int count)
        {
            var shards = new Shard[count];
            for (var i = 0; i < count; i++)
            {
                shards[i].Corners = new Vector2[ShardCutter.MaxCorners];
            }

            return shards;
        }

        private static int CountOf(Shard[] shards)
        {
            var alive = 0;
            for (var i = 0; i < shards.Length; i++)
            {
                alive += shards[i].IsAlive ? 1 : 0;
            }

            return alive;
        }

        private static void Age(Shard[] shards, float deltaTime, float life)
        {
            for (var i = 0; i < shards.Length; i++)
            {
                shards[i].Age += deltaTime;
                shards[i].IsAlive &= shards[i].Age < life;
            }
        }

        private static void Kill(Shard[] shards)
        {
            for (var i = 0; i < shards.Length; i++)
            {
                shards[i].IsAlive = false;
            }
        }

        private void Launch(ref Shard shard, Vector3 middle, Vector2 offset, Vector2 away, Color color, SeededRandom random)
        {
            shard.IsAlive = true;
            shard.Age = 0f;
            shard.Middle = middle;
            shard.Offset = offset;
            shard.Direction = (offset.normalized + away * AwayShare).normalized;
            shard.Burst = random.Range(_numbers.BurstMin, _numbers.BurstMax);
            shard.Drift = random.Range(_numbers.DriftMin, _numbers.DriftMax);
            shard.Spin = random.Range(-MaxSpin, MaxSpin);
            shard.Color = Color.Lerp(color, Color.black, random.Range(0f, ShadeSpread));
        }

        private void DrawAll(Shard[] shards, ShapeBatch batch, bool isCalm, bool hasFlash)
        {
            for (var i = 0; i < shards.Length; i++)
            {
                ref var shard = ref shards[i];
                if (!shard.IsAlive)
                {
                    continue;
                }

                var motion = ShardMotion.At(shard.Age, shard.Burst, shard.Drift, shard.Spin, _numbers, isCalm);
                var way = ScreenPen.Way(motion.Turn) * motion.Scale;
                var center = ScreenPen.ToScreen(shard.Middle) + shard.Offset + shard.Direction * motion.Distance;
                for (var corner = 0; corner < shard.CornerCount; corner++)
                {
                    var point = shard.Corners[corner];
                    _corners[corner] = center + new Vector2(way.x * point.x - way.y * point.y, way.y * point.x + way.x * point.y);
                }

                var flash = hasFlash ? 1f - Mathf.Clamp01(shard.Age / _numbers.FlashSeconds) : 0f;
                _pen.Begin(batch, shard.Middle, motion.Alpha);
                _pen.Fan(center, _corners, shard.CornerCount, Color.Lerp(shard.Color, Color.white, flash));
                _pen.Loop(_corners, shard.CornerCount, InkWidth, ScreenPen.Ink);
            }
        }

        private struct Shard
        {
            public Vector2[] Corners;
            public int CornerCount;
            public bool IsAlive;
            public float Age;
            public Vector3 Middle;
            public Vector2 Offset;
            public Vector2 Direction;
            public float Burst;
            public float Drift;
            public float Spin;
            public Color Color;
        }
    }
}
