using NUnit.Framework;
using Novent.Gameplay.Cameras;
using UnityEngine;

namespace Novent.Tests.Gameplay.Cameras
{
    // Numbers from GDD v0.5 § II.3.9: view 10 u high, 17,8 u wide at 16:9, widening up to 21:9.
    public class GameCameraMathTests
    {
        private const float Wide16By9 = 16f / 9f;
        private const float Wide21By9 = 21f / 9f;
        private const float Tolerance = 1e-4f;

        [Test]
        public void Position_Pitch45_SitsAboveAndSouthOfTargetLookingAtIt()
        {
            var target = new Vector3(3f, 0f, 7f);

            var position = GameCameraMath.Position(target, 45f, 30f);
            var toTarget = target - position;

            Assert.That(toTarget.magnitude, Is.EqualTo(30f).Within(Tolerance));
            Assert.That(toTarget.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(position.y, Is.GreaterThan(target.y));
            Assert.That(position.z, Is.LessThan(target.z));
            Assert.That(Vector3.Angle(toTarget, Vector3.ProjectOnPlane(toTarget, Vector3.up)), Is.EqualTo(45f).Within(0.01f));
            Assert.That(Vector3.Angle(GameCameraMath.Rotation(45f) * Vector3.forward, toTarget), Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void Rotation_AnyPitch_ScreenUpPointsNorth()
        {
            var up = GameCameraMath.Rotation(45f) * Vector3.up;

            Assert.That(up.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(up.z, Is.GreaterThan(0f));
        }

        [Test]
        public void Viewport_16By9Screen_FullScreen()
        {
            var viewport = GameCameraMath.Viewport(Wide16By9, Wide16By9, Wide21By9);

            Assert.That(viewport, Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void Viewport_21By9Screen_FullScreenSoTheViewWidens()
        {
            var viewport = GameCameraMath.Viewport(Wide21By9, Wide16By9, Wide21By9);

            Assert.That(viewport, Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
        }

        [Test]
        public void Viewport_16By10Screen_BarsTopAndBottomKeep16By9()
        {
            const float screen = 16f / 10f;

            var viewport = GameCameraMath.Viewport(screen, Wide16By9, Wide21By9);

            Assert.That(viewport.width, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(screen * viewport.width / viewport.height, Is.EqualTo(Wide16By9).Within(Tolerance));
            Assert.That(viewport.y, Is.EqualTo((1f - viewport.height) * 0.5f).Within(Tolerance));
        }

        [Test]
        public void Viewport_32By9Screen_BarsLeftAndRightCapAt21By9()
        {
            const float screen = 32f / 9f;

            var viewport = GameCameraMath.Viewport(screen, Wide16By9, Wide21By9);

            Assert.That(viewport.height, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(screen * viewport.width / viewport.height, Is.EqualTo(Wide21By9).Within(Tolerance));
            Assert.That(viewport.x, Is.EqualTo((1f - viewport.width) * 0.5f).Within(Tolerance));
        }
    }
}
