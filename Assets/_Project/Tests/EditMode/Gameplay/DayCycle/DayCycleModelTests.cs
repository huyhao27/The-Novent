using Novent.Gameplay.DayCycle;
using Novent.Gameplay.Shared.DayCycle;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.DayCycle
{
    public class DayCycleModelTests
    {
        private DayCycleModel _day;

        [SetUp]
        public void SetUp()
        {
            _day = new DayCycleModel();
        }

        [Test]
        public void FullDay_PassesAllFivePhasesInOrder()
        {
            var seen = new[] { _day.Phase, DayPhase.Preparation, DayPhase.Preparation, DayPhase.Preparation, DayPhase.Preparation };
            _day.TryStartTrip();
            seen[1] = _day.Phase;
            _day.TryEndTrip();
            _day.TryStartTrip();
            seen[2] = _day.Phase;
            _day.TryEndTrip();
            seen[3] = _day.Phase;
            _day.TryEndTrade();
            seen[4] = _day.Phase;

            Assert.That(seen, Is.EqualTo(new[]
            {
                DayPhase.Preparation, DayPhase.Trip1, DayPhase.Trip2, DayPhase.Trade, DayPhase.EndOfDay
            }));
        }

        [Test]
        public void ThirdTrip_IsRefused()
        {
            _day.TryStartTrip();
            _day.TryEndTrip();
            _day.TryStartTrip();
            _day.TryEndTrip();

            Assert.That(_day.TryStartTrip(), Is.False);
            Assert.That(_day.TripsTaken, Is.EqualTo(2));
        }

        [Test]
        public void StartTrip_WhileOneIsOut_IsRefused()
        {
            _day.TryStartTrip();

            Assert.That(_day.TryStartTrip(), Is.False);
        }

        [Test]
        public void Sleep_AtEndOfDay_StartsNextDay()
        {
            _day.TryOpenTrade();
            _day.TryEndTrade();

            Assert.That(_day.TrySleep(), Is.True);
            Assert.That(_day.Day, Is.EqualTo(2));
            Assert.That(_day.Phase, Is.EqualTo(DayPhase.Preparation));
            Assert.That(_day.TripsTaken, Is.Zero);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Sleep_BeforeEndOfDay_IsRefused(int tripsFirst)
        {
            for (var i = 0; i < tripsFirst; i++)
            {
                _day.TryStartTrip();
                _day.TryEndTrip();
            }

            Assert.That(_day.TrySleep(), Is.False);
            Assert.That(_day.Day, Is.EqualTo(1));
        }

        [Test]
        public void OpenTradeEarly_AfterOneTrip_GivesUpSecondTrip()
        {
            _day.TryStartTrip();
            _day.TryEndTrip();

            Assert.That(_day.TryOpenTrade(), Is.True);
            Assert.That(_day.CanStartTrip, Is.False);
        }

        [Test]
        public void OpenTrade_DuringTrip_IsRefused()
        {
            _day.TryStartTrip();

            Assert.That(_day.TryOpenTrade(), Is.False);
        }

        [Test]
        public void EndTrade_OutsideTrade_IsRefused()
        {
            Assert.That(_day.TryEndTrade(), Is.False);
        }

        [Test]
        public void NewModel_InvalidPhaseOrTrips_FallsBackToStartOfDay()
        {
            var model = new DayCycleModel(3, (DayPhase)42, 9);

            Assert.That(model.Phase, Is.EqualTo(DayPhase.Preparation));
            Assert.That(model.TripsTaken, Is.EqualTo(DayCycleModel.MaxTripsPerDay));
        }

        [Test]
        public void NewModel_ClampsDayToAtLeastOne()
        {
            Assert.That(new DayCycleModel(0).Day, Is.EqualTo(1));
        }
    }
}
