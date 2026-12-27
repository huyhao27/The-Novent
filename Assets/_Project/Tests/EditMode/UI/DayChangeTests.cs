using Novent.Gameplay.Shared.Flow;
using Novent.UI.Flow;
using Novent.UI.Hud;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class DayChangeTests
    {
        private DayChange _change;

        [SetUp]
        public void SetUp()
        {
            _change = new DayChange();
            _change.Begin();
        }

        [Test]
        public void Tick_DarkFirst_ThenAsksForTheDay()
        {
            Run(DayChange.FadeInSeconds / 2f);
            Assert.That(_change.IsAsking, Is.False);
            Assert.That(_change.Darkness, Is.EqualTo(0.5f).Within(0.1f));

            Run(DayChange.FadeInSeconds / 2f + 0.05f);
            Assert.That(_change.IsAsking, Is.True);
            Assert.That(_change.Darkness, Is.EqualTo(1f));
        }

        [Test]
        public void Confirm_DayIsHere_TurnsTheNumberThenClears()
        {
            GoDark();
            _change.Confirm();
            Assert.That(_change.Turn, Is.EqualTo(0f));

            Run(DayChange.TurnSeconds + 0.05f);
            Assert.That(_change.Turn, Is.EqualTo(1f));
            Assert.That(_change.IsClearing, Is.False);

            Run(DayChange.ReadSeconds + DayChange.FadeOutSeconds);
            Assert.That(_change.IsDone, Is.True);
        }

        [Test]
        public void Asking_NoAnswer_GivesTheScreenBack()
        {
            GoDark();
            Run(DayChange.AnswerSeconds + DayChange.HurriedFadeOutSeconds + 0.1f);

            Assert.That(_change.IsDone, Is.True);
            Assert.That(_change.Turn, Is.EqualTo(0f));
        }

        [Test]
        public void Press_TooEarly_IsIgnored()
        {
            GoDark();
            _change.Confirm();
            _change.Press();
            Assert.That(_change.IsClearing, Is.False);

            Run(0.4f);
            _change.Press();
            Assert.That(_change.IsClearing, Is.True);
        }

        [Test]
        public void WaitForPress_BadNews_StaysUntilPressed()
        {
            GoDark();
            _change.Confirm();
            _change.WaitForPress();
            Run(20f);
            Assert.That(_change.IsDone, Is.False);

            _change.Press();
            Run(DayChange.HurriedFadeOutSeconds + 0.05f);
            Assert.That(_change.IsDone, Is.True);
        }

        [TestCase(null, GameScene.Port, false)]
        [TestCase(GameScene.Station, GameScene.Port, true)]
        [TestCase(GameScene.Port, GameScene.Station, true)]
        [TestCase(GameScene.Station, GameScene.Expedition, false)]
        [TestCase(GameScene.Port, GameScene.Port, false)]
        public void PlaceFade_OnlyToAndFromThePort(GameScene? from, GameScene to, bool isNeeded)
        {
            Assert.That(PlaceFade.IsNeeded(from, to), Is.EqualTo(isNeeded));
        }

        private void GoDark() => Run(DayChange.FadeInSeconds + 0.05f);

        private void Run(float seconds)
        {
            for (var time = 0f; time < seconds; time += 0.02f)
            {
                _change.Tick(0.02f);
            }
        }
    }
}
