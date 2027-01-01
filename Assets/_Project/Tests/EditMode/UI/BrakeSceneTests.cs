using Novent.UI.Story;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class BrakeSceneTests
    {
        [Test]
        public void Track_HoldsBeforeAndAfter_AndEasesBetween()
        {
            var track = new BrakeScene.Track(new BrakeScene.Key(1f, 0f), new BrakeScene.Key(3f, 8f, BrakeScene.Ease.In));

            Assert.That(track.At(0f), Is.EqualTo(0f));
            Assert.That(track.At(2f), Is.EqualTo(2f));
            Assert.That(track.At(9f), Is.EqualTo(8f));
        }

        [Test]
        public void View_StaysOnTheSheet_ThroughTheWholeScene()
        {
            for (var second = 0f; second <= BrakeScene.Length; second += 0.05f)
            {
                var view = BrakeScene.View(second, 9f / 16f);

                Assert.That(view.xMin, Is.GreaterThanOrEqualTo(-0.01f), "at " + second);
                Assert.That(view.xMax, Is.LessThanOrEqualTo(BrakeScene.SheetWidth + 0.01f), "at " + second);
                Assert.That(view.yMax, Is.LessThanOrEqualTo(BrakeScene.SheetHeight + 0.01f), "at " + second);
            }
        }
    }
}
