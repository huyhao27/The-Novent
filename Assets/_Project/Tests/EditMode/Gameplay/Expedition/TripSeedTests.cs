using Novent.Gameplay.Expedition;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Expedition
{
    public class TripSeedTests
    {
        // Reference values from the web prototype, so both generate the same maps.
        [TestCase(1, 2, 2208026769u)]
        [TestCase(1, 3, 383674058u)]
        [TestCase(-5, 2, 4288816502u)]
        [TestCase(123456, 7, 1843322731u)]
        public void For_WorldAndDay_MatchesThePrototype(int worldSeed, int day, uint expected)
        {
            Assert.That(TripSeed.For(worldSeed, day, true, 267u), Is.EqualTo(expected));
        }

        [Test]
        public void For_MooringBroken_IsTheFirstMapEveryDay()
        {
            Assert.That(TripSeed.For(1, 3, false, 267u), Is.EqualTo(267u));
        }
    }
}
