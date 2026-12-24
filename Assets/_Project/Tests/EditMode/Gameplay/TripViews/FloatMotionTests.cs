using Novent.Gameplay.Content;
using Novent.Gameplay.TripViews;
using Novent.Tests.Gameplay.Content;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.TripViews
{
    /// <summary>Reads the real tables, so a renamed column fails here.</summary>
    public sealed class FloatMotionTests
    {
        private FloatMotion _floats;

        [SetUp]
        public void SetUp()
        {
            var content = new ContentDatabase(ProjectContent.Read("Tables", "*.csv"));
            _floats = new FloatMotion(content.Rows("FloatProfile"), content.Rows("FloatRule"));
        }

        [Test]
        public void Pose_Pickup_BobsWithinItsHeight()
        {
            var highest = 0f;
            for (var time = 0f; time < 2.6f; time += 0.05f)
            {
                highest = Mathf.Max(highest, Mathf.Abs(_floats.Pose(FloatIds.Pickup, "a", Vector2.zero, time).Height));
            }

            Assert.That(highest, Is.EqualTo(0.1f).Within(0.005f));
        }

        [Test]
        public void Pose_UnknownProfile_StandsStill()
        {
            var pose = _floats.Pose("Wreck", "a", Vector2.zero, 3f);

            Assert.That(pose.Height, Is.EqualTo(0f));
            Assert.That(pose.Tilt, Is.EqualTo(0f));
        }

        [Test]
        public void Pose_Frozen_KeepsTurning()
        {
            var early = _floats.Pose("DL-G02", "a", Vector2.zero, 0f, true);
            var late = _floats.Pose("DL-G02", "a", Vector2.zero, 2f, true);

            Assert.That(late.Tilt - early.Tilt, Is.EqualTo(20f).Within(0.01f));
        }

        [Test]
        public void HeadingTilt_Species_ComesFromTheTable()
        {
            Assert.That(_floats.HeadingTilt("DL-G04"), Is.EqualTo(0.9f));
            Assert.That(_floats.HitShift("DL-G05"), Is.EqualTo(0.05f));
        }
    }
}
