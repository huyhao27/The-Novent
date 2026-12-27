using Novent.Gameplay.Cameras;
using Novent.Gameplay.Shared.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Cameras
{
    public sealed class CapturePullTests
    {
        private const float Step = 0.02f;
        private const float Tolerance = 1e-3f;
        private static readonly Vector2 s_halfView = new Vector2(11.5f, 6.5f);

        private CapturePullSettings _settings;
        private CapturePull _pull;

        [SetUp]
        public void SetUp()
        {
            _settings = new CapturePullSettings();
            _pull = new CapturePull(_settings);
        }

        [Test]
        public void Step_ProgressGrows_ClosesInFasterTowardsTheEnd()
        {
            Hold(0f, 0.5f);
            Assert.That(_pull.Zoom, Is.EqualTo(0.02f).Within(Tolerance));
            Hold(0.5f, 0.5f);
            Assert.That(_pull.Zoom, Is.EqualTo(0.05f).Within(Tolerance));
            Hold(1f, 0.5f);

            Assert.That(_pull.Zoom, Is.EqualTo(0.14f).Within(Tolerance));
            Assert.That(_pull.Share, Is.EqualTo(0.35f).Within(Tolerance));
        }

        [Test]
        public void Step_AttackFromTheEdge_OpensTheViewAgain()
        {
            Hold(1f, 0.5f);

            Hold(1f, 0.5f, isThreatened: true);

            Assert.That(_pull.Zoom, Is.EqualTo(0.07f).Within(Tolerance));
        }

        [Test]
        public void LetGo_Caught_PushesOnceMoreThenReturns()
        {
            Hold(1f, 0.5f);

            _pull.LetGo(true);
            Run(0.06f);
            Assert.That(_pull.Zoom, Is.EqualTo(0.17f).Within(Tolerance));
            Run(0.4f);

            Assert.That(_pull.IsActive, Is.False);
            Assert.That(_pull.Zoom, Is.EqualTo(0f));
        }

        [Test]
        public void LetGo_Escaped_OnlyReturns()
        {
            Hold(1f, 0.5f);
            _pull.LetGo(false);

            var last = _pull.Zoom;
            for (var time = 0f; time < 0.4f; time += Step)
            {
                _pull.Step(Step);
                Assert.That(_pull.Zoom, Is.LessThanOrEqualTo(last));
                last = _pull.Zoom;
            }

            Assert.That(_pull.IsActive, Is.False);
        }

        [Test]
        public void Hold_AgainWhileReturning_GoesOnFromThere()
        {
            Hold(1f, 0.5f);
            _pull.LetGo(false);
            Run(0.1f);
            var before = _pull.Zoom;

            _pull.Hold(Shot(1f));
            _pull.Step(0f);

            Assert.That(_pull.Zoom, Is.EqualTo(before).Within(Tolerance));
        }

        [Test]
        public void ScreenOffset_EarlyInTheCapture_IsStill()
        {
            Hold(0.6f, 0.5f);
            Assert.That(_pull.ScreenOffset, Is.EqualTo(Vector2.zero));

            Hold(1f, 0.5f);

            Assert.That(_pull.ScreenOffset.magnitude, Is.InRange(1e-4f, _settings.Tremble * 1.01f));
        }

        [Test]
        public void SafeZoom_CreatureNearTheEdge_DoesNotCloseIn()
        {
            _pull.Hold(new CaptureShot("a", Vector2.zero, IsoView.PlaneRight * 11f, 1f, false, false));
            Run(0.5f);

            Assert.That(_pull.SafeZoom(Vector2.zero, Vector2.zero, s_halfView, false), Is.EqualTo(0f));
        }

        [Test]
        public void SafeZoom_ReducedMotion_IsHalf()
        {
            Hold(1f, 0.5f);

            Assert.That(_pull.SafeZoom(Vector2.zero, Vector2.zero, s_halfView, false), Is.EqualTo(0.14f).Within(Tolerance));
            Assert.That(_pull.SafeZoom(Vector2.zero, Vector2.zero, s_halfView, true), Is.EqualTo(0.07f).Within(Tolerance));
        }

        [Test]
        public void Focus_AtTheBounds_StaysInside()
        {
            Hold(1f, 0.5f);

            var focus = _pull.Focus(Vector2.zero, new Rect(-5f, -5f, 5.2f, 10f));

            Assert.That(focus.x, Is.EqualTo(0.2f).Within(Tolerance));
        }

        private static CaptureShot Shot(float progress, bool isThreatened = false)
        {
            return new CaptureShot("a", Vector2.zero, new Vector2(2f, 0f), progress, false, isThreatened);
        }

        private void Hold(float progress, float seconds, bool isThreatened = false)
        {
            for (var time = 0f; time < seconds; time += Step)
            {
                _pull.Hold(Shot(progress, isThreatened));
                _pull.Step(Step);
            }
        }

        private void Run(float seconds)
        {
            for (var left = Mathf.RoundToInt(seconds / Step); left > 0; left--)
            {
                _pull.Step(Step);
            }
        }
    }
}
