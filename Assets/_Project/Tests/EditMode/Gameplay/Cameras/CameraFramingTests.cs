using Novent.Gameplay.Cameras;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Cameras
{
    public sealed class CameraFramingTests
    {
        private const float Tolerance = 0.001f;

        [TestCase(1920, 1080)]
        [TestCase(1920, 1200)]
        [TestCase(2560, 1600)]
        [TestCase(2560, 1080)]
        [TestCase(3440, 1440)]
        public void Viewport_SupportedScreens_HaveNoBars(int width, int height)
        {
            Assert.That(CameraFraming.Viewport((float)width / height, CameraSettings.MaxAspect), Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
        }

        [TestCase(16f / 9f)]
        [TestCase(4f / 3f)]
        [TestCase(2.4f)]
        public void Viewport_NormalScreen_UsesAllOfIt(float aspect)
        {
            Assert.That(CameraFraming.Viewport(aspect, 2.4f), Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void Viewport_UltraWideScreen_LeavesEqualBars()
        {
            var viewport = CameraFraming.Viewport(4.8f, 2.4f);

            Assert.That(viewport.width, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(viewport.x, Is.EqualTo(0.25f).Within(Tolerance));
        }

        [Test]
        public void HalfView_AnyScreen_KeepsTheHeightAndCapsTheWidth()
        {
            Assert.That(CameraFraming.HalfView(6.5f, 1f, 2.4f), Is.EqualTo(new Vector2(6.5f, 6.5f)));
            Assert.That(CameraFraming.HalfView(6.5f, 5f, 2.4f).x, Is.EqualTo(15.6f).Within(Tolerance));
        }

        [Test]
        public void TryHitPlane_AlongTheView_ReturnsThePointLookedAt()
        {
            var origin = IsoView.PushBack(new Vector2(12f, -7f).ToWorld(), -80f);

            Assert.That(CameraFraming.TryHitPlane(origin, IsoView.Forward, out var plane), Is.True);
            Assert.That(plane.x, Is.EqualTo(12f).Within(Tolerance));
            Assert.That(plane.y, Is.EqualTo(-7f).Within(Tolerance));
        }

        [Test]
        public void TryHitPlane_LookingUp_Fails()
        {
            Assert.That(CameraFraming.TryHitPlane(Vector3.up, Vector3.up, out _), Is.False);
            Assert.That(CameraFraming.TryHitPlane(Vector3.up, Vector3.right, out _), Is.False);
        }

        [Test]
        public void UnderHeight_RaisedPoint_ShowsAtTheSameScreenSpot()
        {
            var plane = new Vector2(3f, 4f);

            var under = IsoView.UnderHeight(plane, -12f);

            var expected = IsoView.ToScreen(plane);
            var actual = IsoView.ToScreen(under, -12f);
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(Tolerance));
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(Tolerance));
        }
    }
}
