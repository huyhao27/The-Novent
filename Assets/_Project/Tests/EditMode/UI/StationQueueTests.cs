using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Tests.UI.Fakes;
using Novent.UI.Flow;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class StationQueueTests
    {
        private FakeWorld _world;
        private FakePort _port;
        private UiInbox _inbox;
        private StationQueue _queue;

        [SetUp]
        public void SetUp()
        {
            _world = new FakeWorld();
            _port = new FakePort();
            _inbox = new UiInbox();
            _queue = new StationQueue(_inbox, _world, _port, _world);
        }

        [TearDown]
        public void TearDown()
        {
            _inbox.Dispose();
        }

        [Test]
        public void Next_NothingHappened_IsNone()
        {
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));
        }

        [Test]
        public void Next_ChoiceStillOpenAfterLoading_ComesBackWithoutAnUnreadReport()
        {
            _world.LastResult = new TripResult { IsAwaitingChoice = true };

            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.TripReport));
        }

        [Test]
        public void Next_TripReportAndSceneWaiting_ShowsReportThenScene()
        {
            _world.LastResult = new TripResult { Outcome = TripOutcome.Returned };
            _world.PendingSceneId = "UI-05";
            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(_world.LastResult));

            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.TripReport));
            _inbox.MarkTripRead();
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.Dialogue));
        }

        [Test]
        public void Next_SceneShownButNotConfirmedByTheHostYet_IsNotShownAgain()
        {
            _world.PendingSceneId = "UI-05";
            _queue.MarkShown(StationScreen.Dialogue);

            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));

            _world.PendingSceneId = "VO-2";
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.Dialogue));
        }

        [Test]
        public void Next_ChapterEndReached_ShowsOnceUnlessSeen()
        {
            _world.Reached.Add(GameIds.MilestoneChapterEnd);
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.ChapterEnd));

            _world.Flags.Add(StoryFlags.ChapterEndSeen);
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));
        }

        [Test]
        public void Next_DuringTripOrSession_WaitsUntilItIsOver()
        {
            _world.PendingSceneId = "UI-05";
            _world.Current = new TripContext(1, 1u, default);
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));

            _world.Current = null;
            _port.Session = _port;
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));
        }
    }
}
