using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Tests.Gameplay.Chapter;
using Novent.Tests.UI.Fakes;
using Novent.UI.Screens;
using Novent.UI.Station;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public sealed class AirlockPresenterTests
    {
        [TestCase(DayPhase.Morning, "Chuyến sáng")]
        [TestCase(DayPhase.Afternoon, "Chuyến chiều")]
        [TestCase(DayPhase.Evening, "Chuyến đêm")]
        public void Build_UsesTheWebTripNameForEachPhase(DayPhase phase, string expected)
        {
            using var rig = new ChapterRig();
            rig.Day.Set(1, phase);
            var airlock = new AirlockPresenter(new UiText(rig.Texts), new FakeHost(), rig.Equipment, rig.Storage,
                rig.Day, rig.Expedition, rig.Requests, () => PlayerId.Local, () => false, rig.Expedition,
                () => false, () => rig.Session.Players);

            Assert.That(airlock.Build().Subtitle, Is.EqualTo(expected));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Primary_PumpCanStopAndResume_InBothInputModes(bool tap)
        {
            using var rig = new ChapterRig();
            rig.Depart();
            rig.RunOutOfOxygen();
            var airlock = new AirlockPresenter(new UiText(rig.Texts), new FakeHost(), rig.Equipment, rig.Storage,
                rig.Day, rig.Expedition, rig.Requests, () => PlayerId.Local, () => false, rig.Expedition,
                () => tap, () => rig.Session.Players);
            airlock.Reset();

            var pump = airlock.Build().Primary;
            var start = tap ? pump.Pressed : pump.PointerHeld;
            var stop = tap ? pump.Pressed : pump.PointerReleased;
            start();
            rig.Expedition.Step(1f);
            stop();
            rig.Expedition.Step(1f);

            StationOxygenState partial = rig.Expedition.OxygenOf(PlayerId.Local);
            Assert.That(partial.Amount, Is.EqualTo(partial.Capacity / 2f));
            Assert.That(rig.Expedition.Current, Is.Null);
            start();
            rig.Expedition.Step(1f);
            Assert.That(rig.Expedition.Current, Is.Not.Null);
        }
    }
}
