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
