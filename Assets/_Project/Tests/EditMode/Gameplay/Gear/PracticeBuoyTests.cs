using Novent.Gameplay.Shared.Gear;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear
{
    public sealed class PracticeBuoyTests
    {
        [TestCase(5f, 0f, true)]
        [TestCase(5f, 0.5f, true)]
        [TestCase(5f, 0.7f, false)]
        [TestCase(-5f, 0f, false)]
        [TestCase(12f, 0f, false)]
        public void IsHit_TakesShotsAlongTheAimWithinRange(float x, float y, bool expected)
        {
            Assert.That(PracticeBuoy.IsHit(Vector2.zero, Vector2.right, 10f, new Vector2(x, y)), Is.EqualTo(expected));
        }
    }
}
