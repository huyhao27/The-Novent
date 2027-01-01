using Novent.UI.Story;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public sealed class VipFlightTests
    {
        [TestCase(1)]
        [TestCase(2)]
        public void At_LeavesTheParkingPlaceAndComesBackWithoutAJump(int laps)
        {
            var last = VipFlight.At(0f, laps);
            var farthest = 0f;
            for (var i = 1; i <= 400; i++)
            {
                var place = VipFlight.At(i / 400f, laps);
                Assert.That(Vector2.Distance(last, place), Is.LessThan(1f));
                farthest = Mathf.Max(farthest, Vector2.Distance(VipFlight.Parked, place));
                last = place;
            }

            Assert.That(last, Is.EqualTo(VipFlight.Parked));
            Assert.That(farthest, Is.GreaterThan(6f));
        }

        [TestCase("fizzo-gap", true)]
        [TestCase("dobu-nhan", true)]
        [TestCase("fizzo-loa", false)]
        [TestCase("UI-05", false)]
        public void IsNeeded_OnlyForTalksAtThePort(string sceneId, bool expected)
        {
            Assert.That(VipPortBackdrop.IsNeeded(sceneId), Is.EqualTo(expected));
        }
    }
}
