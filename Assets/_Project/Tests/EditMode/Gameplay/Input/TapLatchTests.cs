using Novent.Gameplay.Input;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Input
{
    public class TapLatchTests
    {
        private const float StepSeconds = 0.02f;

        private TapLatch _latch;

        [SetUp]
        public void SetUp()
        {
            _latch = new TapLatch();
        }

        [Test]
        public void Step_SecondPress_LetsGoWhileWorking()
        {
            Assert.That(_latch.Step(true, false, StepSeconds), Is.True);
            Assert.That(_latch.Step(false, true, StepSeconds), Is.True);

            Assert.That(_latch.Step(true, true, StepSeconds), Is.False);
            Assert.That(_latch.Step(false, true, StepSeconds), Is.False);
        }

        [Test]
        public void Step_WorkEnds_LetsGo()
        {
            _latch.Step(true, false, StepSeconds);
            _latch.Step(false, true, StepSeconds);

            Assert.That(_latch.Step(false, false, StepSeconds), Is.False);
        }

        [Test]
        public void Step_NothingStarts_LetsGoAfterTheWait()
        {
            _latch.Step(true, false, StepSeconds);

            for (var waited = StepSeconds; waited < TapLatch.StartSeconds - StepSeconds; waited += StepSeconds)
            {
                Assert.That(_latch.Step(false, false, StepSeconds), Is.True, waited.ToString());
            }
            _latch.Step(false, false, StepSeconds);
            _latch.Step(false, false, StepSeconds);

            Assert.That(_latch.Step(false, false, StepSeconds), Is.False);
        }

        [Test]
        public void Step_PressAfterItLetGo_StartsAgain()
        {
            _latch.Step(true, false, StepSeconds);
            _latch.Step(false, true, StepSeconds);
            _latch.Step(false, false, StepSeconds);

            Assert.That(_latch.Step(true, false, StepSeconds), Is.True);
        }

        [Test]
        public void Release_WhileOn_StaysOff()
        {
            _latch.Step(true, false, StepSeconds);

            _latch.Release();

            Assert.That(_latch.Step(false, true, StepSeconds), Is.False);
        }
    }
}
