// The save service serializes through the engine, so these run in the Unity test runner only.
#if !NOVENT_HARNESS
using Novent.Core.Events;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Worlds;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Trade
{
    public sealed class TradeSaveTests
    {
        [Test]
        public void WorldOpened_SavedMidSession_EndsTheEveningAndSaysWhy()
        {
            using var rig = new TradeRig();
            var world = new WorldInfo { Name = "a", Slot = "a", Seed = 1 };
            rig.Save.OpenEmpty("a");
            rig.OpenTutorial();
            EventBus<WorldSavingEvent>.Publish(new WorldSavingEvent(world));

            EventBus<WorldOpenedEvent>.Publish(new WorldOpenedEvent(world, false));
            rig.Run(0.02f);

            Assert.IsNull(rig.Trade.Session);
            Assert.AreEqual(DayPhase.Sleep, rig.Crew.Phase);
            Assert.AreEqual("trade.abandoned", rig.Trade.Notice.Key);
            Assert.AreEqual(0, rig.Storage.Tally);
        }
    }
}
#endif
