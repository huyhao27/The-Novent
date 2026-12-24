using Novent.Gameplay.Hazards;
using Novent.Gameplay.Shared.Hazards;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Hazards
{
    /// <summary>Golden values come from the design demo's phase functions at the same steps.</summary>
    public sealed class HazardTimelineTests
    {
        private const double Step = 0.02;

        [TestCase(0, 0, 0f)]
        [TestCase(1, 0, 0.04f)]
        [TestCase(100, 0, 4f)]
        [TestCase(899, 0, 35.96f)]
        [TestCase(900, 1, 0f)]
        [TestCase(901, 1, 0.04f)]
        [TestCase(1000, 1, 4f)]
        public void At_Debris_TravelsAndStartsOver(int step, int cycle, float travelled)
        {
            var moment = HazardTimeline.At(TestHazards.Debris, 36f, 0f, step, Step);

            Assert.That(moment.Phase, Is.EqualTo(HazardPhase.Active));
            Assert.That(moment.Cycle, Is.EqualTo(cycle));
            Assert.That(moment.Travelled, Is.EqualTo(travelled).Within(0.0001f));
        }

        [TestCase(0, HazardPhase.Warning, 0)]
        [TestCase(124, HazardPhase.Active, 0)]
        [TestCase(125, HazardPhase.Resting, 1)]
        [TestCase(249, HazardPhase.Resting, 1)]
        [TestCase(250, HazardPhase.Warning, 1)]
        [TestCase(300, HazardPhase.Active, 1)]
        public void At_CableWithOffset_FollowsItsRhythm(int step, HazardPhase phase, int cycle)
        {
            var moment = HazardTimeline.At(TestHazards.Cable, 4f, 2.5f, step, Step);

            Assert.That(moment.Phase, Is.EqualTo(phase));
            Assert.That(moment.Cycle, Is.EqualTo(cycle));
        }

        [TestCase(99, HazardPhase.Resting, 0.99f)]
        [TestCase(100, HazardPhase.Warning, 0f)]
        [TestCase(125, HazardPhase.Warning, 0.5f)]
        [TestCase(150, HazardPhase.Active, 0f)]
        [TestCase(225, HazardPhase.Active, 0.5f)]
        [TestCase(300, HazardPhase.Resting, 0f)]
        public void At_Vent_WarnsForASecondBeforeBlowing(int step, HazardPhase phase, float progress)
        {
            var moment = HazardTimeline.At(TestHazards.Vent, 12f, 0f, step, Step);

            Assert.That(moment.Phase, Is.EqualTo(phase));
            Assert.That(moment.PhaseProgress, Is.EqualTo(progress).Within(0.0001f));
        }

        [Test]
        public void At_DebrisWithPause_WarnsAtStartBeforeEachPass()
        {
            var debris = TestHazards.Debris;
            debris.RestSeconds = 4f;

            Assert.That(HazardTimeline.At(debris, 36f, 0f, 124, Step).Phase, Is.EqualTo(HazardPhase.Resting));
            Assert.That(HazardTimeline.At(debris, 36f, 0f, 125, Step).Phase, Is.EqualTo(HazardPhase.Warning));
            Assert.That(HazardTimeline.At(debris, 36f, 0f, 200, Step).Phase, Is.EqualTo(HazardPhase.Active));
            Assert.That(HazardTimeline.At(debris, 36f, 0f, 1100, Step).Cycle, Is.EqualTo(1));
        }
    }
}
