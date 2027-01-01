using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.TripViews;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.TripViews
{
    public sealed class TripFlowTests
    {
        private FakeScenes _scenes;
        private TripFlow _flow;

        [SetUp]
        public void SetUp()
        {
            _scenes = new FakeScenes();
            var session = new OfflineSession(1);
            _flow = new TripFlow(_scenes, () => session);
        }

        [TearDown]
        public void TearDown()
        {
            _flow.Dispose();
        }

        [Test]
        public void TripStarted_InStation_GoesOut()
        {
            _scenes.Current = GameScene.Station;

            EventBus<TripStartedEvent>.Publish(new TripStartedEvent(new TripContext(1, 1, DayPhase.Morning)));

            Assert.That(_scenes.Requested, Is.EqualTo(GameScene.Expedition));
        }

        [Test]
        public void TripEnded_InExpedition_GoesHome()
        {
            _scenes.Current = GameScene.Expedition;

            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(new TripResult()));

            Assert.That(_scenes.Requested, Is.EqualTo(GameScene.Station));
        }

        [TestCase(null)]
        [TestCase(GameScene.MainMenu)]
        [TestCase(GameScene.Expedition)]
        public void TripStarted_Elsewhere_StaysThere(GameScene? scene)
        {
            _scenes.Current = scene;

            EventBus<TripStartedEvent>.Publish(new TripStartedEvent(new TripContext(1, 1, DayPhase.Morning)));

            Assert.That(_scenes.Requested, Is.Null);
        }

        [TestCase(TripOutcome.Returned, true)]
        [TestCase(TripOutcome.OutOfOxygen, false)]
        [TestCase(TripOutcome.Abandoned, false)]
        public void TripEnded_OnlyAWayHomeIsCut(TripOutcome outcome, bool isCut)
        {
            _flow.Dispose();
            var cuts = 0;
            var session = new OfflineSession(1);
            _flow = new TripFlow(_scenes, () => session, (_, swap) => cuts++);
            _scenes.Current = GameScene.Expedition;

            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(new TripResult { Outcome = outcome }));

            Assert.That(cuts, Is.EqualTo(isCut ? 1 : 0));
            Assert.That(_scenes.Requested, Is.EqualTo(isCut ? (GameScene?)null : GameScene.Station));
        }

        [Test]
        public void TripEnded_ByBeacon_IsNotCut()
        {
            _flow.Dispose();
            var cuts = 0;
            var session = new OfflineSession(1);
            _flow = new TripFlow(_scenes, () => session, (_, swap) => cuts++);
            _scenes.Current = GameScene.Expedition;

            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(new TripResult { Outcome = TripOutcome.Returned, ByBeacon = true }));

            Assert.That(cuts, Is.Zero);
            Assert.That(_scenes.Requested, Is.EqualTo(GameScene.Station));
        }

        private sealed class FakeScenes : ISceneFlow
        {
            public GameScene? Current { get; set; }

            public GameScene? Requested { get; private set; }

            public void GoTo(GameScene scene)
            {
                Requested = scene;
            }
        }
    }
}
