// The save service serializes through the engine, so these run in the Unity test runner only.
#if !NOVENT_HARNESS
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Worlds;
using Novent.Gameplay.Trade;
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

        [Test]
        public void ServicesMet_AfterSaveAndLoad_AreStillMet()
        {
            using var rig = new TradeRig();
            var world = new WorldInfo { Name = "a", Slot = "a", Seed = 1 };
            rig.Save.OpenEmpty("a");
            rig.OpenTutorial();
            var history = rig.Session.State.History;
            history.MarkSeen(ServiceKind.Recharge);
            history.MarkSeen(ServiceKind.Hull);
            history.MarkFinished(ServiceKind.Hull);
            EventBus<WorldSavingEvent>.Publish(new WorldSavingEvent(world));

            Assert.IsTrue(rig.Save.TryGet(TradeSaveData.Key, out TradeSaveData loaded));

            Assert.IsTrue(loaded.HasSeen(ServiceKind.Recharge));
            Assert.IsTrue(loaded.HasSeen(ServiceKind.Hull));
            Assert.IsFalse(loaded.HasSeen(ServiceKind.Diagnosis));
            Assert.IsFalse(loaded.HasFinished(ServiceKind.Recharge));
            Assert.IsTrue(loaded.HasFinished(ServiceKind.Hull));
        }

        [Test]
        public void Vip_NoSceneSavedAndReloaded_LetsTheCrewSleep()
        {
            using var rig = new TradeRig();
            var world = new WorldInfo { Name = "vip", Slot = "vip", Seed = 7 };
            rig.Save.OpenEmpty(world.Slot);
            EventBus<WorldSavingEvent>.Publish(new WorldSavingEvent(world));
            rig.Save.Save();

            Assert.That(rig.Save.Load(world.Slot), Is.True);
            EventBus<WorldOpenedEvent>.Publish(new WorldOpenedEvent(world, false));
            Assert.That(rig.Trade.PendingSceneId, Is.Null);
            Assert.That(rig.Trade.TryQueueBeforeSleep(), Is.False);
        }

        [Test]
        public void VipVisit_SaveAndReloadAbandonsOpenTradeButKeepsVisitHistory()
        {
            using var rig = new TradeRig();
            var world = new WorldInfo { Name = "vip", Slot = "vip", Seed = 7 };
            rig.Save.OpenEmpty(world.Slot);
            rig.Trade.SaveWorld = () =>
            {
                EventBus<WorldSavingEvent>.Publish(new WorldSavingEvent(world));
                rig.Save.Save();
            };
            rig.Crew.Milestones.Add(GameIds.MilestoneLinh);
            rig.Stock("CGO-101", 20);
            rig.OpenNormal(TradeRig.Line("CGO-101", 20));
            var history = rig.Session.State.History;
            history.elonko.step = VipOrderStep.AwaitingCraft;
            history.trumbo.step = VipOrderStep.Complete;
            Assert.That(rig.RunUntil(() => rig.Trade.VisitLineId == "VO_FIZ_C1"), Is.True);

            Assert.That(rig.Save.Load(world.Slot), Is.True);
            EventBus<WorldOpenedEvent>.Publish(new WorldOpenedEvent(world, false));
            rig.Trade.Step(TradeRig.Step);
            Assert.That(rig.Trade.Session, Is.Null);
            Assert.That(rig.Trade.VisitLineId, Is.Null);
            Assert.That(rig.Crew.Phase, Is.EqualTo(DayPhase.Sleep));
            Assert.That(rig.Storage.Count("CGO-101"), Is.Zero);
            Assert.That(rig.Storage.Tally, Is.Zero);
            Assert.That(rig.Trade.SessionsPlayed, Is.Zero);
            Assert.That(rig.Trade.IsRecipeUnlocked(VipOrder.Core), Is.True);
            Assert.That(rig.Trade.HasTrumboSign, Is.True);
            rig.Trade.SaveWorld();
            Assert.That(rig.Save.TryGet(TradeSaveData.Key, out TradeSaveData restored), Is.True);
            Assert.That(restored.elonko.visits, Is.EqualTo(1));
            Assert.That(restored.elonko.lastVisitSession, Is.EqualTo(1));
        }

        [Test]
        public void VipDeliveryScene_SaveAndReloadStillHandsOverExactlyOnce()
        {
            using var rig = new TradeRig();
            var world = new WorldInfo { Name = "vip", Slot = "vip", Seed = 7 };
            rig.Save.OpenEmpty(world.Slot);
            rig.Crew.Milestones.Add(GameIds.MilestoneLinh);
            rig.Stock("CGO-101", 1);
            rig.OpenNormal(TradeRig.Line("CGO-101", 1));
            rig.Session.State.History.trumbo.step = VipOrderStep.AwaitingDelivery;
            rig.Stock(VipOrder.Sign, 1);
            rig.Trade.Step(300f);

            Assert.That(rig.Trade.PendingSceneId, Is.EqualTo("fizzo-gap"));
            Assert.That(rig.Trade.TryFinishScene("fizzo-gap"), Is.True);
            rig.Crew.Set(4, DayPhase.Evening);
            Assert.That(rig.Trade.TryQueueBeforeSleep(), Is.True);
            Assert.That(rig.Trade.PendingSceneId, Is.EqualTo("dobu-nhan"));
            EventBus<WorldSavingEvent>.Publish(new WorldSavingEvent(world));
            rig.Save.Save();
            Assert.That(rig.Save.Load(world.Slot), Is.True);
            EventBus<WorldOpenedEvent>.Publish(new WorldOpenedEvent(world, false));

            Assert.That(rig.Trade.PendingSceneId, Is.EqualTo("dobu-nhan"));
            Assert.That(rig.Trade.TryFinishScene("dobu-nhan"), Is.True);
            Assert.That(rig.Trade.TryFinishScene("dobu-nhan"), Is.False);
            Assert.That(rig.Storage.Tally, Is.EqualTo(180));
            Assert.That(rig.Trade.Reputation, Is.EqualTo(15));
            Assert.That(rig.Trade.HasTrumboSign, Is.True);
        }
    }
}
#endif
