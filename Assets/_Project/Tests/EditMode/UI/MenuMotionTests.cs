using Novent.UI.Menu;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public sealed class MenuMotionTests
    {
        [TestCase(1920, 1080, 0, 0, 1920, 1080)]
        [TestCase(1600, 1080, -320, 0, 1920, 1080)]
        [TestCase(2560, 1080, 0, -216, 2560, 1440)]
        public void ArtBounds_CoversViewportWithTheWebAnchor(float width, float height, float x, float y, float artWidth, float artHeight)
        {
            var bounds = MenuMotion.ArtBounds(new Vector2(width, height));
            Assert.That(bounds.x, Is.EqualTo(x).Within(0.001f));
            Assert.That(bounds.y, Is.EqualTo(y).Within(0.001f));
            Assert.That(bounds.width, Is.EqualTo(artWidth).Within(0.001f));
            Assert.That(bounds.height, Is.EqualTo(artHeight).Within(0.001f));
        }

        [Test]
        public void Particle_TankMotion_RisesAndStaysInTheGlass()
        {
            var motion = new MenuMotion(164);
            for (var i = 0; i < MenuMotion.ParticleCount; i++)
            {
                var particle = motion.Particle(i);
                Assert.That(particle.Position.x, Is.InRange(1158f, 1466f));
                Assert.That(particle.Position.y, Is.InRange(400f, 776f));
                Assert.That(particle.IsStreak, Is.EqualTo(i % 3 == 0));
            }
            var before = motion.Particle(1);
            motion.Step(0.01f, false);
            Assert.That(motion.Particle(1).Position.y, Is.LessThan(before.Position.y));
        }

        [Test]
        public void Flicker_BaseLightAndDriftlife_UseTheWebCadence()
        {
            var motion = new MenuMotion(1);
            motion.Step(1, false);

            Assert.That(MenuMotion.Flicker(0, 1), Is.EqualTo(0.2623f).Within(0.0001f));
            Assert.That(motion.LightAlpha(0), Is.InRange(0.01f, 0.35f));
            Assert.That(motion.Drift(0, false).Offset.x, Is.EqualTo(2.823f).Within(0.002f));
            Assert.That(motion.Drift(0, false).Offset.y, Is.EqualTo(6.267f).Within(0.002f));
            Assert.That(motion.Drift(0, true).Offset.x, Is.EqualTo(5.063f).Within(0.002f));
        }

        [Test]
        public void Spark_AppearsAtAWebOutletBetweenFourAndNineSeconds_ThenFades()
        {
            var motion = new MenuMotion(1);
            motion.Step(3.99f, false);
            Assert.That(motion.Spark(0).Alpha, Is.Zero);
            Assert.That(MenuMotion.SparkDelay(0), Is.EqualTo(4));
            Assert.That(MenuMotion.SparkDelay(1), Is.EqualTo(9));

            for (var i = 0; i < 502 && motion.Spark(0).Alpha == 0; i++)
            {
                motion.Step(0.01f, false);
            }
            Assert.That(motion.Time, Is.InRange(4f, 9.01f));
            Assert.That(motion.Spark(0).Alpha, Is.GreaterThan(0));
            var outlets = new[]
            {
                new Vector2(1122, 397), new Vector2(1028, 454),
                new Vector2(1150, 424), new Vector2(1478, 418), new Vector2(1823, 436), new Vector2(1822, 470),
                new Vector2(1094, 520), new Vector2(1146, 800)
            };
            Assert.That(outlets, Does.Contain(motion.SparkOrigin));
            motion.Step(0.56f, false);
            Assert.That(motion.Spark(0).Alpha, Is.Zero);
        }

        [Test]
        public void Step_ReducedMotion_ShowsStaticGlassWithNoAnimatedEffects()
        {
            var motion = new MenuMotion(164);
            motion.Step(4, false);
            motion.Step(20, true);

            Assert.That(motion.Time, Is.EqualTo(4f));
            Assert.That(motion.CoreAlpha, Is.EqualTo(0.12f));
            Assert.That(motion.LightAlpha(0), Is.Zero);
            Assert.That(motion.Drift(2, false).Offset, Is.EqualTo(Vector2.zero));
            Assert.That(motion.Drift(1, true).Angle, Is.Zero);
            Assert.That(motion.Particle(1).Alpha, Is.Zero);
            Assert.That(motion.Spark(0).Alpha, Is.Zero);
        }
    }
}
