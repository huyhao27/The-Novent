using Novent.Gameplay.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Cameras
{
    public sealed class CameraFollowTests
    {
        private const float Frame = 1f / 60f;
        private const float Tolerance = 0.01f;

        [Test]
        public void Step_TargetInsideDeadZone_StaysStill()
        {
            var follow = new CameraFollow(new CameraSettings());
            follow.Snap(Vector2.zero);

            Run(follow, new Vector2(0.9f, 0f), Vector2.zero, 120);

            Assert.That(follow.Focus, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Step_TargetFarAway_SettlesOneDeadZoneBehind()
        {
            var follow = new CameraFollow(new CameraSettings());
            follow.Snap(Vector2.zero);

            Run(follow, new Vector2(10f, 0f), Vector2.zero, 600);

            Assert.That(follow.Focus.x, Is.EqualTo(9f).Within(Tolerance));
            Assert.That(follow.Focus.y, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Step_OneLongFrame_DoesNotOvershoot()
        {
            var follow = new CameraFollow(new CameraSettings());
            follow.Snap(Vector2.zero);

            follow.Step(new Vector2(10f, 0f), Vector2.zero, 1f);

            Assert.That(follow.Focus.x, Is.InRange(0f, 9f));
        }

        [Test]
        public void Step_LookAhead_SlidesTheFocusAndComesBack()
        {
            var follow = new CameraFollow(new CameraSettings());
            follow.Snap(Vector2.zero);

            Run(follow, Vector2.zero, new Vector2(0f, 2f), 600);
            var slid = follow.Focus.y;
            Run(follow, Vector2.zero, Vector2.zero, 600);

            Assert.That(slid, Is.EqualTo(2f).Within(Tolerance));
            Assert.That(follow.Focus.y, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Step_WithBounds_NeverLeavesThem()
        {
            var follow = new CameraFollow(new CameraSettings()) { Bounds = new Rect(0f, 0f, 5f, 5f) };
            follow.Snap(new Vector2(-3f, 2f));
            Assert.That(follow.Focus, Is.EqualTo(new Vector2(0f, 2f)));

            for (var i = 0; i < 600; i++)
            {
                follow.Step(new Vector2(50f, 2f), new Vector2(2f, 0f), Frame);
                Assert.That(follow.Focus.x, Is.InRange(0f, 5f));
            }
        }

        [Test]
        public void Step_NoTimePassed_ChangesNothing()
        {
            var follow = new CameraFollow(new CameraSettings());
            follow.Snap(Vector2.one);

            follow.Step(new Vector2(20f, 20f), Vector2.zero, 0f);

            Assert.That(follow.Focus, Is.EqualTo(Vector2.one));
        }

        private static void Run(CameraFollow follow, Vector2 target, Vector2 lookAhead, int frames)
        {
            for (var i = 0; i < frames; i++)
            {
                follow.Step(target, lookAhead, Frame);
            }
        }
    }
}
