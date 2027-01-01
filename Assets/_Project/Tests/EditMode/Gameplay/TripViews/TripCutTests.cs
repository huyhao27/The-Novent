using Novent.Gameplay.Shared.Flow;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class TripCutTests
    {
        [TestCase(true, 1, false, 0f, 1.25f, 2.1f, 2.6f)]
        [TestCase(true, 3, false, 0f, 1.25f, 2.1f, 2.6f)]
        [TestCase(true, 4, false, 1.1f, 1.25f, 2.1f, 2.4f)]
        [TestCase(true, 1, true, 0f, 0.3f, 0.6f, 0.6f)]
        [TestCase(false, 1, false, 0f, 1.05f, 2.4f, 2.4f)]
        [TestCase(false, 4, false, 0.45f, 1.05f, 1.45f, 1.45f)]
        [TestCase(false, 9, true, 0f, 0.3f, 0.6f, 0.6f)]
        public void Beats_AreThoseOfTheWeb(bool isOut, int times, bool isReduced, float start, float swap, float free, float end)
        {
            var cut = TripCut.Of(isOut, times, isReduced);

            Assert.That(new[] { cut.Start, cut.Swap, cut.Free, cut.End }, Is.EqualTo(new[] { start, swap, free, end }));
        }

        [Test]
        public void WayOut_RisesThroughTheLidThenOutOfTheDoor()
        {
            var cut = TripCut.Of(true, 1, false);

            Assert.That(cut.At(1.1f).Hatch.Value.Height, Is.EqualTo(HatchPose.Top).Within(0.001f));
            Assert.That(cut.At(1.1f).Leaves, Is.Null);
            Assert.That(cut.At(1.3f).Hatch, Is.Null);
            Assert.That(cut.At(1.3f).Sink, Is.EqualTo(1f));
            Assert.That(cut.At(2.1f).Sink, Is.EqualTo(0f).Within(0.001f));
            Assert.That(cut.At(2.5f).Leaves, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void WayHome_SinksOnlyOverTheDoorAndLandsInTheRoom()
        {
            var cut = TripCut.Of(false, 1, false);

            Assert.That(cut.At(0.9f).Sink, Is.EqualTo(1f));
            Assert.That(cut.At(0.9f).Leaves, Is.EqualTo(0f).Within(0.001f));
            Assert.That(cut.At(1.1f).Hatch.Value.Height, Is.EqualTo(HatchPose.Top).Within(0.001f));
            Assert.That(cut.At(1.9f).Hatch.Value.Height, Is.EqualTo(0f).Within(0.001f));

            var away = TripCut.Of(false, 1, false, false);

            Assert.That(away.Start, Is.EqualTo(0.9f));
            Assert.That(away.At(0.95f).Sink, Is.EqualTo(0f));
            Assert.That(away.At(0.95f).Leaves, Is.Null);
        }

        [TestCase(true, false)]
        [TestCase(false, false)]
        [TestCase(true, true)]
        public void Cover_IsFullAtTheSwapAndGoneAtTheEnd(bool isOut, bool isReduced)
        {
            var cut = TripCut.Of(isOut, 1, isReduced);

            Assert.That(cut.Cover(cut.Swap), Is.EqualTo(1f).Within(0.001f));
            Assert.That(cut.Cover(cut.Start), Is.EqualTo(0f));
            Assert.That(cut.Cover(cut.End), Is.EqualTo(0f));
        }
    }
}
