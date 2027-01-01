using Novent.Gameplay.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.EditMode.Gameplay.Visuals
{
    public sealed class FootLockTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void Step_BodyMovesOnAPlantedFoot_FootStays()
        {
            var foot = new FootLock();
            foot.Step(Vector2.zero, true, 0f, 0.57f, true, Frame, out _);

            var at = foot.Step(new Vector2(-0.2f, 0f), true, 0.3f, 0.57f, true, Frame, out _);

            Assert.That(at, Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void Step_SwingEnds_FootLandsOnTheClip()
        {
            var foot = new FootLock();
            foot.Step(Vector2.zero, true, 0f, 0.57f, true, Frame, out _);
            foot.Step(new Vector2(-0.2f, 0f), true, 0.6f, 0.57f, true, Frame, out _);

            var at = foot.Step(new Vector2(0.3f, 0f), true, 0.02f, 0.57f, true, Frame, out _);

            Assert.That(foot.IsPlanted, Is.True);
            Assert.That(at.x, Is.EqualTo(0.3f));
        }

        [Test]
        public void Step_StandingAndOtherFootInTheAir_Waits()
        {
            var foot = new FootLock();
            foot.Step(Vector2.zero, false, 0f, 0.57f, true, Frame, out _);

            foot.Step(new Vector2(0.1f, 0f), false, 0f, 0.57f, false, Frame, out _);
            Assert.That(foot.IsPlanted, Is.True);

            foot.Step(new Vector2(0.1f, 0f), false, 0f, 0.57f, true, Frame, out var lift);
            Assert.That(foot.IsPlanted, Is.False);
            Assert.That(lift, Is.GreaterThan(0f));
        }
    }
}
