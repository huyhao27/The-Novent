using Novent.Gameplay.Shared.Common;
using Novent.Tests.UI.Fakes;
using Novent.UI.Hud;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.UI
{
    public class HudLogicTests
    {
        [Test]
        public void NoticeQueue_SameTextAgain_RestartsItInsteadOfStacking()
        {
            var queue = new NoticeQueue(3, 2f);
            queue.Add("a", NoticeKind.Info);
            queue.Tick(1.5f);

            queue.Add("a", NoticeKind.Info);

            Assert.That(queue.Items, Has.Count.EqualTo(1));
            Assert.That(queue.Tick(1.5f), Is.False);
            Assert.That(queue.Tick(1f), Is.True);
        }

        [Test]
        public void NoticeQueue_Full_WarningStaysAndTheOldestOtherGoes()
        {
            var queue = new NoticeQueue(2, 2f);
            queue.Add("danger", NoticeKind.Warning);
            queue.Add("old", NoticeKind.Info);

            queue.Add("new", NoticeKind.Good);

            Assert.That(queue.Items[0].Text, Is.EqualTo("danger"));
            Assert.That(queue.Items[1].Text, Is.EqualTo("new"));
        }

        [Test]
        public void PickupFeed_SameItem_AddsUpAndMovesToTheEnd()
        {
            var feed = new PickupFeed(3, 2f);
            feed.Add("a", 1);
            feed.Add("b", 1);

            feed.Add("a", 2);

            Assert.That(feed.Items, Has.Count.EqualTo(2));
            Assert.That(feed.Items[1].Id, Is.EqualTo("a"));
            Assert.That(feed.Items[1].Quantity, Is.EqualTo(3));
        }

        [TestCase(100f, OxygenLevel.Fine)]
        [TestCase(50f, OxygenLevel.Half)]
        [TestCase(25f, OxygenLevel.Low)]
        [TestCase(10f, OxygenLevel.Critical)]
        [TestCase(0f, OxygenLevel.Critical)]
        public void OxygenReader_Level_ChangesAtTheThresholds(float oxygen, OxygenLevel expected)
        {
            var reader = new OxygenReader(new HudSettings());

            Assert.That(reader.LevelOf(new FakeDiver { Oxygen = oxygen }), Is.EqualTo(expected));
        }

        [Test]
        public void OxygenReader_Drain_IsFastAgainstTheCalmestSeen()
        {
            var reader = new OxygenReader(new HudSettings());
            var diver = new FakeDiver { OxygenDrain = 1f };
            Assert.That(reader.IsDrainingFast(diver), Is.False);

            diver.OxygenDrain = 1.5f;
            Assert.That(reader.IsDrainingFast(diver), Is.True);

            diver.OxygenDrain = 1f;
            Assert.That(reader.IsDrainingFast(diver), Is.False);
            diver.TowedPodId = GameIds.PodIngrid;
            Assert.That(reader.IsDrainingFast(diver), Is.True);
        }

        [Test]
        public void ScreenAnchor_PointOutside_LandsOnTheBorderInItsDirection()
        {
            var area = new Rect(-100f, -50f, 200f, 100f);
            var point = new Vector2(400f, 0f);

            Assert.That(ScreenAnchor.TryClampToEdge(area, 10f, ref point, out var angle), Is.True);
            Assert.That(point.x, Is.EqualTo(90f).Within(0.01f));
            Assert.That(angle, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void ScreenAnchor_SamePlaceOnTheBorder_SlidesAlongIt()
        {
            var area = new Rect(-100f, -50f, 200f, 100f);
            var corner = new Vector2(-60f, -40f);
            var side = new Vector2(90f, 30f);

            var alongBottom = ScreenAnchor.KeepApart(area, 10f, 20f, new[] { corner, corner + new Vector2(20f, 0f) }, corner);
            var alongRight = ScreenAnchor.KeepApart(area, 10f, 20f, new[] { side }, side);

            Assert.That(alongBottom, Is.EqualTo(corner + new Vector2(40f, 0f)));
            Assert.That(alongRight, Is.EqualTo(side + new Vector2(0f, -20f)));
        }

        [Test]
        public void ScreenAnchor_PointInside_IsLeftAlone()
        {
            var point = new Vector2(20f, 10f);

            Assert.That(ScreenAnchor.TryClampToEdge(new Rect(-100f, -50f, 200f, 100f), 10f, ref point, out _), Is.False);
            Assert.That(point, Is.EqualTo(new Vector2(20f, 10f)));
        }
    }
}
