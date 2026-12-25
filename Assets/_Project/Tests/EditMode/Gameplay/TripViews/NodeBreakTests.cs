using Novent.Core.Rng;
using Novent.Gameplay.Content;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    /// <summary>Reads the real NodeBreakVisual numbers.</summary>
    public sealed class NodeBreakTests
    {
        private const float Tolerance = 1e-3f;

        private NodeBreakNumbers _numbers;
        private ShardField _field;

        [SetUp]
        public void SetUp()
        {
            _numbers ??= new NodeBreakNumbers(new ContentDatabase(ProjectContent.Read("Tables", "*.csv")));
            _field = new ShardField(_numbers);
        }

        [Test]
        public void Break_OneNode_GivesShardsAndCrumbsOfTheTable()
        {
            Break(1);

            Assert.That(_field.ShardCount, Is.InRange(_numbers.ShardsMin, _numbers.ShardsMax));
            Assert.That(_field.CrumbCount, Is.InRange(_numbers.CrumbsMin, _numbers.CrumbsMax));
        }

        [Test]
        public void Break_ManyNodes_StaysWithinTheLimit()
        {
            for (var i = 0; i < 20; i++)
            {
                Break(i);
            }

            Assert.That(_field.ShardCount, Is.EqualTo(_numbers.MaxShards));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Step_WholeLife_LeavesNothing(bool isCalm)
        {
            Break(1);
            var life = isCalm ? _numbers.CalmLifeSeconds : _numbers.LifeSeconds;

            _field.Step(life - 0.01f, isCalm);
            Assert.That(_field.ShardCount, Is.GreaterThan(0));
            _field.Step(0.02f, isCalm);

            Assert.That(_field.ShardCount + _field.CrumbCount, Is.EqualTo(0));
        }

        [Test]
        public void At_Calm_StaysInPlace()
        {
            var motion = ShardMotion.At(0.5f, 1f, 0.2f, 0.5f, _numbers, true);

            Assert.That(motion.Distance, Is.EqualTo(0f));
            Assert.That(motion.Turn, Is.EqualTo(0f));
            Assert.That(motion.Alpha, Is.LessThan(1f));
        }

        [Test]
        public void At_AfterTheBurst_DriftsOnAndFades()
        {
            var burst = ShardMotion.At(_numbers.BurstSeconds, 1f, 0.2f, 0f, _numbers, false);
            var later = ShardMotion.At(_numbers.BurstSeconds + 1f, 1f, 0.2f, 0f, _numbers, false);
            var end = ShardMotion.At(_numbers.LifeSeconds, 1f, 0.2f, 0f, _numbers, false);

            Assert.That(burst.Distance, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(later.Distance, Is.EqualTo(1.2f).Within(Tolerance));
            Assert.That(burst.Alpha, Is.EqualTo(1f));
            Assert.That(end.Alpha, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(end.Scale, Is.EqualTo(_numbers.EndScale).Within(Tolerance));
        }

        [TestCase(6)]
        [TestCase(9)]
        public void Cut_AllPieces_FillTheFrame(int pieces)
        {
            var cutter = new ShardCutter();
            var size = new Vector2(1.5f, 1f);
            var corners = new Vector2[ShardCutter.MaxCorners];
            cutter.Scatter(pieces, size, new SeededRandom(5));

            var area = 0f;
            for (var i = 0; i < pieces; i++)
            {
                var count = cutter.Cut(i, pieces, size, corners);
                for (var a = 0; a < count; a++)
                {
                    var b = corners[(a + 1) % count];
                    area += (corners[a].x * b.y - corners[a].y * b.x) / 2f;
                }
            }

            Assert.That(area, Is.EqualTo(size.x * size.y).Within(Tolerance));
        }

        private void Break(int seed)
        {
            _field.Break(seed, Vector3.zero, Vector2.one, Vector2.right, Color.white);
        }
    }
}
