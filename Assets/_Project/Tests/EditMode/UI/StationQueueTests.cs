using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Tests.UI.Fakes;
using Novent.Tests.Gameplay.Chapter;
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
            TripCut.Playing = null;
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

        // Web order on the way home: sink into the door, change the scene, climb out, then the report.
        [Test]
        public void Next_WayHomeStillPlaying_HoldsTheReportBack()
        {
            _world.LastResult = new TripResult { Outcome = TripOutcome.Returned };
            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(_world.LastResult));
            var cut = TripCut.Of(false, 1, false);

            Assert.That(cut.At(0.9f).Sink, Is.EqualTo(1f));
            Assert.That(cut.Swap, Is.GreaterThan(0.9f));
            Assert.That(cut.At(1.9f).Hatch.Value.Height, Is.EqualTo(0f).Within(0.001f));
            TripCut.Playing = cut.At(1.9f);
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));

            TripCut.Playing = null;
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.TripReport));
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

        [Test]
        public void Next_ReturnedBeforeCrew_ShowsOnlyOneDialogueAtTheRest()
        {
            var session = new CrewSession();
            session.Join(7);
            _queue = new StationQueue(_inbox, _world, _port, _world, () => session);
            _world.Current = new TripContext(1, 1u, default);
            _world.PendingSceneId = "UI-05";
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));

            _world.IsLocalHome = true;
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.Dialogue));
            _queue.MarkShown(StationScreen.Dialogue);
            _world.PendingSceneId = "VO-2";
            _world.Current = null;
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));
        }

        [Test]
        public void Next_CrewInTradingHour_LeavesDialogueQueued()
        {
            var session = new CrewSession();
            session.Join(7);
            _queue = new StationQueue(_inbox, _world, _port, _world, () => session);
            _world.PendingSceneId = "UI-05";
            _port.Session = _port;
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.None));

            _port.Session = null;
            Assert.That(_queue.Next(), Is.EqualTo(StationScreen.Dialogue));
        }
    }
}
