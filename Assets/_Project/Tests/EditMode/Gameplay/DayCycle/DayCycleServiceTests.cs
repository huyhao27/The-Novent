using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.DayCycle
{
    public class DayCycleServiceTests
    {
        private ChapterRig _rig;

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void Skip_Morning_IsRefused()
        {
            _rig.Skip();

            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Morning));
            Assert.That(_rig.Day.CheckSkip().Reason.Key, Is.EqualTo("daycycle.no-morning-skip"));
        }

        [Test]
        public void Skip_FromAfternoon_WalksToSleepAndStops()
        {
            _rig.Trip();
            _rig.Skip();
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Evening));
            _rig.Skip();
            _rig.Skip();

            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Sleep));
            Assert.That(_rig.Expedition.CheckDepart().Reason.Key, Is.EqualTo("daycycle.time-to-sleep"));
        }

        [Test]
        public void Skip_TwoPlayersRequestTheSameAfternoon_StopsAtEvening()
        {
            _rig.Day.Set(1, DayPhase.Afternoon);
            var request = new SkipPhaseRequest { Day = 1, Phase = DayPhase.Afternoon };

            _rig.Requests.Deliver(new PlayerId(1), request);
            _rig.Requests.Deliver(new PlayerId(2), request);

            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Evening));
        }

        [Test]
        public void Skip_RequestFromAnEarlierDay_IsRefused()
        {
            _rig.Day.Set(2, DayPhase.Afternoon);

            _rig.Requests.Deliver(new PlayerId(1), new SkipPhaseRequest { Day = 1, Phase = DayPhase.Afternoon });

            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Afternoon));
        }

        [Test]
        public void Sleep_BeforeEvening_IsRefused()
        {
            _rig.Sleep();
            _rig.Trip();
            _rig.Sleep();

            Assert.That(_rig.Day.Day, Is.EqualTo(1));
            Assert.That(_rig.Day.CheckSleep().Reason.Key, Is.EqualTo("daycycle.not-evening"));
        }

        [Test]
        public void Sleep_InTheEvening_StartsTheNextDayAndClearsTheReport()
        {
            var days = new List<int>();
            EventBus<DayStartedEvent>.Subscribe(e => days.Add(e.Day));
            _rig.Trip();
            _rig.Trip();
            Assert.That(_rig.Expedition.LastResult, Is.Not.Null);

            _rig.Sleep();

            Assert.That(days, Is.EqualTo(new[] { 2 }));
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Morning));
            Assert.That(_rig.Expedition.LastResult, Is.Null);
        }

        [Test]
        public void Sleep_WhileCrewVoteIsRequired_DirectRequestCannotAdvanceDay()
        {
            var guest = _rig.Session.Join(7);
            _rig.Day.NeedsCrewVote = () => _rig.Session.Players.Count > 1;
            _rig.Day.Set(1, DayPhase.Sleep);

            _rig.Sleep();
            _rig.Requests.Deliver(guest, new SleepRequest());

            Assert.That(_rig.Day.Day, Is.EqualTo(1));
            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Sleep));
        }

        [Test]
        public void SkipAndSleep_WhileOut_AreRefused()
        {
            _rig.Day.Set(1, DayPhase.Afternoon);
            _rig.Depart();
            _rig.Skip();
            _rig.Sleep();

            Assert.That(_rig.Day.Phase, Is.EqualTo(DayPhase.Afternoon));
        }

        [Test]
        public void Restore_LaterDay_AnnouncesPhaseButNoNewDay()
        {
            var days = 0;
            var phases = 0;
            EventBus<DayStartedEvent>.Subscribe(_ => days++);
            EventBus<DayPhaseChangedEvent>.Subscribe(_ => phases++);

            _rig.Day.Restore(5, DayPhase.Evening);
            Assert.That((days, phases), Is.EqualTo((0, 1)));

            _rig.Day.ApplySynced(6, DayPhase.Morning);
            Assert.That((days, phases), Is.EqualTo((1, 2)));
        }
    }
}
