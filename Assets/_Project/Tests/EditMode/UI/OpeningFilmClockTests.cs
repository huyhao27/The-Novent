using Novent.UI.Menu.Opening;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public sealed class OpeningFilmClockTests
    {
        [Test]
        public void SkipScene_BeforeGuardThenAfterGuard_AdvancesOnlyOnce()
        {
            var clock = new OpeningFilmClock();
            clock.Step(0.1, 50, true);
            Assert.That(clock.SkipScene(), Is.False);
            for (var i = 0; i < 3; i++)
            {
                clock.Step(0.1, 50, true);
            }
            Assert.That(clock.SkipScene(), Is.True);
            Assert.That(clock.SkipScene(), Is.False);
            clock.Step(0.1, 50, true);
            Assert.That(clock.Scene, Is.EqualTo(2));
            Assert.That(clock.Time, Is.Zero);
            Assert.That(clock.SkipScene(), Is.False);
        }

        [Test]
        public void Step_SilentPlayback_VisitsEightScenesAndEnds()
        {
            var clock = new OpeningFilmClock();
            var frameCount = 0;
            for (var scene = 1; scene <= 8; scene++)
            {
                Assert.That(clock.Scene, Is.EqualTo(scene));
                while (clock.Scene == scene && !clock.IsDone && frameCount++ < 520)
                {
                    clock.Step(0.1, 60, false);
                }
            }
            Assert.That(clock.IsDone, Is.True);
            Assert.That(frameCount * 0.1, Is.EqualTo(43).Within(0.8));
        }

        [Test]
        public void Step_VoiceStillReading_HoldsAtMostFifteenSeconds()
        {
            var clock = new OpeningFilmClock();
            for (var i = 0; i < 60; i++)
            {
                clock.Step(0.1, 50, true);
            }
            Assert.That(clock.Scene, Is.EqualTo(1));
            Assert.That(clock.Time, Is.EqualTo(5.5));
            for (var i = 0; i < 150; i++)
            {
                clock.Step(0.1, 50, true);
            }
            Assert.That(clock.Scene, Is.EqualTo(2));
        }

        [Test]
        public void SkipFilm_AtFirstFrame_FinishesWithoutAdvancing()
        {
            var clock = new OpeningFilmClock();
            clock.SkipFilm();
            clock.Step(0.1, 60, false);
            Assert.That(clock.IsDone, Is.True);
            Assert.That(clock.Scene, Is.EqualTo(1));
        }
    }
}
