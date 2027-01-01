using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Map;
using Novent.UI.Hints;
using Novent.Tests.UI.Fakes;
using Novent.Tests.Gameplay.Audio;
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

        [TestCase(0, "")]
        [TestCase(1, "\u203A")]
        [TestCase(2, "\u203A\u203A")]
        public void OxygenReader_DrainMarks_UseTheSimulatedMultiplier(int marks, string expected)
        {
            var flyer = new FakeDiver { OxygenDrain = 2f, OxygenDrainMarks = marks };
            Assert.That(OxygenReader.DrainMarks(flyer), Is.EqualTo(expected));
        }

        [TestCase(false, false, false, true)]
        [TestCase(true, false, true, false)]
        [TestCase(true, false, false, false)]
        [TestCase(false, false, true, false)]
        [TestCase(false, true, false, false)]
        public void DayClock_Visibility_OnlyInStation(bool flying, bool trading, bool expedition, bool shown)
        {
            Assert.That(DayClock.IsVisible(flying, trading, expedition), Is.EqualTo(shown));
        }

        [TestCase(DayPhase.Morning, 0, 2, 60f)]
        [TestCase(DayPhase.Afternoon, 1, 1, -60f)]
        [TestCase(DayPhase.Evening, 2, 0, -180f)]
        [TestCase(DayPhase.Sleep, 2, 0, -180f)]
        public void DayClock_Phase_ShowsSliceTripsAndAngle(DayPhase phase, int slice, int trips, float angle)
        {
            Assert.That(DayClock.ActiveSlice(phase), Is.EqualTo(slice));
            Assert.That(DayClock.TripsLeft(phase), Is.EqualTo(trips));
            Assert.That(DayClock.NeedleAngle(phase), Is.EqualTo(angle));
        }

        [Test]
        public void DayClock_Advances_OnlyForLaterSlicesOnTheSameDay()
        {
            Assert.That(DayClock.Advances(2, DayPhase.Morning, 2, DayPhase.Evening), Is.True);
            Assert.That(DayClock.Advances(2, DayPhase.Evening, 2, DayPhase.Sleep), Is.False);
            Assert.That(DayClock.Advances(2, DayPhase.Sleep, 3, DayPhase.Morning), Is.False);
        }

        [Test]
        public void OxygenReader_Distance_UsesEachFlyerAndTheAirlock()
        {
            var scene = new MapScene { Id = SceneIds.Belt, AirlockPoint = new Vector2(3f, 4f) };
            var first = new FakeDiver { Oxygen = 25f, MaxOxygen = 50f };
            var second = new FakeDiver { Position = new Vector2(3f, 16.5f), Oxygen = 25f };
            var reader = new OxygenReader(new HudSettings());

            Assert.That(OxygenReader.DistanceToStation(scene, first), Is.EqualTo(5));
            Assert.That(OxygenReader.DistanceToStation(scene, second), Is.EqualTo(13));
            Assert.That(reader.LevelOf(first), Is.EqualTo(OxygenLevel.Half));
            Assert.That(reader.LevelOf(second), Is.EqualTo(OxygenLevel.Low));
            Assert.That(OxygenReader.DistanceToStation(new MapScene { Id = SceneIds.Cinder }, first), Is.Null);
        }

        [TestCase(OxygenLevel.Half, 0.6f)]
        [TestCase(OxygenLevel.Low, 1.5f)]
        [TestCase(OxygenLevel.Critical, 0.7f)]
        public void OxygenReader_Flash_RepeatsOnlyAtLowAndCritical(OxygenLevel level, float interval)
        {
            Assert.That(OxygenReader.Flash(level, 0f, false), Is.EqualTo(1f));
            Assert.That(OxygenReader.Flash(level, 0.5f, true), Is.Zero);
            Assert.That(OxygenReader.Flash(level, interval, false), Is.EqualTo(level == OxygenLevel.Half ? 0f : 1f));
            Assert.That(OxygenReader.Flash(OxygenLevel.Fine, interval, false), Is.Zero);
        }

        [TestCase(OxygenLevel.Half, null)]
        [TestCase(OxygenLevel.Low, "ui.hud.oxygen-low")]
        [TestCase(OxygenLevel.Critical, "ui.hud.oxygen-critical")]
        public void OxygenReader_WarningText_IsOnlyForLowAndCritical(OxygenLevel level, string key)
        {
            Assert.That(OxygenReader.WarningKey(level), Is.EqualTo(key));
        }

        [Test]
        public void CompassPart_FindReturn_UsesOnlyCloserKnownActiveBeacons()
        {
            var scene = new MapScene
            {
                AirlockPoint = new Vector2(30f, 0f),
                Beacons = new[]
                {
                    new BeaconPoint("unknown", Vector2.right, null),
                    new BeaconPoint("inactive", Vector2.right * 2f, "locked") { IsKnown = true },
                    new BeaconPoint("tied", Vector2.up * 30f, null) { IsKnown = true },
                    new BeaconPoint("closer", Vector2.up * 20f, null) { IsKnown = true }
                }
            };
            var flyer = new FakeDiver { Oxygen = 50f };
            Assert.That(CompassPart.TryFindReturn(scene, flyer, OxygenLevel.Half, false, out var target, out var beacon), Is.True);
            Assert.That(beacon, Is.True);
            Assert.That(target, Is.EqualTo(scene.Beacons[3].Position));
            scene.Beacons[3].IsActive = false;
            Assert.That(CompassPart.TryFindReturn(scene, flyer, OxygenLevel.Half, false, out target, out beacon), Is.True);
            Assert.That(beacon, Is.False);
            Assert.That(target, Is.EqualTo(scene.AirlockPoint.Value));
        }

        [TestCase(SceneIds.Cinder, 50f, OxygenLevel.Half, false, 50f, false)]
        [TestCase(SceneIds.Belt, 51f, OxygenLevel.Fine, false, 50f, false)]
        [TestCase(SceneIds.Belt, 0f, OxygenLevel.Critical, false, 50f, false)]
        [TestCase(SceneIds.Belt, 25f, OxygenLevel.Low, true, 50f, false)]
        [TestCase(SceneIds.Belt, 50f, OxygenLevel.Half, false, 6f, false)]
        [TestCase(SceneIds.Belt, 50f, OxygenLevel.Half, false, 6.1f, true)]
        public void CompassPart_FindReturn_HonorsVisibilityGates(string sceneId, float oxygen, OxygenLevel level,
            bool holding, float distance, bool expected)
        {
            var scene = new MapScene { Id = sceneId, AirlockPoint = Vector2.right * distance };
            var flyer = new FakeDiver { Oxygen = oxygen };
            Assert.That(CompassPart.TryFindReturn(scene, flyer, level, holding, out _, out _), Is.EqualTo(expected));
        }

        [Test]
        public void GuidancePlacement_ViewportAndHud_EvaluateTheTargetSeparately()
        {
            var viewport = new Rect(-100f, -50f, 200f, 100f);
            var hud = new Rect(-10f, -10f, 20f, 20f);
            Assert.That(GuidancePlacement.IsVisible(viewport, new Vector2(100f, 0f)), Is.True);
            Assert.That(GuidancePlacement.IsVisible(viewport, new Vector2(101f, 0f)), Is.False);
            Assert.That(GuidancePlacement.IsObscured(hud, Vector2.zero), Is.True);
            Assert.That(GuidancePlacement.IsObscured(hud, new Vector2(10f, 0f)), Is.False);
            Assert.That(GuidancePlacement.ShowTargetArrow(0.249f), Is.True);
            Assert.That(GuidancePlacement.ShowTargetArrow(0.25f), Is.False);
        }

        [Test]
        public void GuidancePlacement_NearEdgeAndHud_MovesTheCardWithoutTurningThePointer()
        {
            var root = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var area = (RectTransform)root.transform;
                area.sizeDelta = new Vector2(500f, 300f);
                var panel = new GameObject("HUD", typeof(RectTransform));
                var obstacle = (RectTransform)panel.transform;
                obstacle.SetParent(area, false);
                obstacle.sizeDelta = new Vector2(65f, 260f);
                obstacle.localPosition = new Vector2(150f, 0f);

                var origin = new Vector2(60f, 0f);
                var point = GuidancePlacement.Place(area, origin, Vector2.right, 70f, 44f, new[] { obstacle });
                var half = 44f * 1.6f / 2f;
                Assert.That(point.x - half, Is.GreaterThanOrEqualTo(area.rect.xMin));
                Assert.That(point.x + half, Is.LessThanOrEqualTo(area.rect.xMax));
                Assert.That(GuidancePlacement.IsCovered(area, new[] { obstacle }, point), Is.False);
                Assert.That(point, Is.Not.EqualTo(origin + Vector2.right * 112f));
                Assert.That(GuidancePlacement.Rotation(Vector2.right) * Vector3.right, Is.EqualTo(Vector3.right));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void HintSteps_ReturnMarker_YieldsToOxygenGuidanceAtHalf()
        {
            var step = System.Linq.Enumerable.First(HintSteps.All, hint => hint.Id == "return");
            var facts = new HintFacts { Place = HintPlace.Flying, IsInBelt = true, Home = Vector2.right, OxygenRatio = 0.5f };
            Assert.That(step.When(facts), Is.True);
            Assert.That(step.Target(facts), Is.Null);
            facts.OxygenRatio = 0.501f;
            Assert.That(step.Target(facts), Is.EqualTo(Vector2.right));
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
        public void FightLine_OnlyDuringTheFight_SaysWhatToDoNow()
        {
            var boss = new FakeBoss { AnchorsLeft = 2 };
            Assert.That(ObjectivePart.FightLine(null).IsEmpty, Is.True);
            Assert.That(ObjectivePart.FightLine(boss).IsEmpty, Is.True);

            boss.IsFighting = true;
            Assert.That(ObjectivePart.FightLine(boss).ToString(), Is.EqualTo("ui.hud.boss-anchors(2)"));

            boss.Phase = 2;
            Assert.That(ObjectivePart.FightLine(boss).Key, Is.EqualTo("ui.hud.boss-loose"));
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
