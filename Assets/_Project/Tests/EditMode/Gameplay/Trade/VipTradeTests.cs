using System.Linq;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Workshop;
using Novent.Gameplay.Trade;
using Novent.Tests.Gameplay.Content;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Trade
{
    public sealed class VipTradeTests
    {
        [TestCase(false, true)]
        [TestCase(true, false)]
        public void Settle_WithoutLinhOrRepairedPort_DoesNotIntroduceElonko(bool hasLinh, bool portWorks)
        {
            using var rig = new TradeRig();
            rig.Crew.ArePortRoomsWorking = portWorks;
            if (hasLinh)
            {
                rig.Crew.Milestones.Add(GameIds.MilestoneLinh);
            }
            // A broken port sells three portions at most (U-110).
            Open(rig, portWorks ? 20 : 3);
            rig.Trade.Step(300f);
            Assert.That(rig.Trade.PendingSceneId, Is.Null);
            Assert.That(rig.Trade.TryQueueBeforeSleep(), Is.False);
        }

        [Test]
        public void Settle_MainSceneTakesTheEvening_IntroducesElonkoOverRadioNextEvening()
        {
            using var rig = ReadyRig();
            rig.Crew.PendingSceneId = GameIds.MilestoneFirstOrder;
            Open(rig);
            rig.Trade.Step(300f);
            Assert.That(rig.Trade.PendingSceneId, Is.Null);

            rig.Crew.PendingSceneId = null;
            rig.Trade.MainSceneFinished();
            Assert.That(rig.Trade.TryQueueBeforeSleep(), Is.False);
            rig.Crew.Set(4, DayPhase.Evening);
            Assert.That(rig.Trade.TryQueueBeforeSleep(), Is.True);
            Assert.That(rig.Trade.PendingSceneId, Is.EqualTo("fizzo-loa"));
        }

        [Test]
        public void Settle_NoMainScene_IntroducesElonkoThenTrumboOnLaterDay()
        {
            using var rig = ReadyRig();
            Settle(rig);
            Assert.That(rig.Trade.PendingSceneId, Is.EqualTo("fizzo-gap"));
            Assert.That(rig.Trade.IsRecipeUnlocked(VipOrder.Core), Is.False);
            Assert.That(rig.Trade.TryFinishScene("dobu-gap"), Is.False);
            Assert.That(rig.Trade.TryFinishScene("fizzo-gap"), Is.True);
            Assert.That(rig.Trade.IsRecipeUnlocked(VipOrder.Core), Is.True);

            rig.Crew.Set(3, DayPhase.Evening);
            Settle(rig);
            Assert.That(rig.Trade.PendingSceneId, Is.Null);
            Assert.That(rig.Trade.IsRecipeUnlocked(VipOrder.Sign), Is.False);

            rig.Crew.Set(4, DayPhase.Evening);
            Settle(rig);
            Assert.That(rig.Trade.PendingSceneId, Is.EqualTo("dobu-gap"));
            Assert.That(rig.Trade.TryFinishScene("dobu-gap"), Is.True);
            Assert.That(rig.Trade.IsRecipeUnlocked(VipOrder.Sign), Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Craft_ElonkoUsesLowestQualityAndPaysOnlyReputation(int lowest)
        {
            using var rig = ReadyRig();
            Settle(rig);
            rig.Trade.TryFinishScene("fizzo-gap");
            rig.Storage.AddSpecimen(Sample("wrong", "DL-G02", 3));
            rig.Storage.AddSpecimen(Sample("best", "DL-G05", 3));
            rig.Storage.AddSpecimen(Sample("low", "DL-G05", lowest));
            rig.Stock("RES-106", 3);
            Assert.That(rig.Trade.TryCraft(VipOrder.Core), Is.False);
            Assert.That(rig.Storage.Specimens.Count, Is.EqualTo(3));
            Assert.That(rig.Storage.Count("RES-106"), Is.EqualTo(3));
            rig.Stock("RES-104", 1);

            Assert.That(rig.Trade.TryCraft(VipOrder.Core), Is.True);
            Assert.That(rig.Storage.Specimens.Select(sample => sample.Id),
                Is.EqualTo(lowest == 3 ? new[] { "wrong", "low" } : new[] { "wrong", "best" }));
            Assert.That(rig.Storage.Count("RES-106"), Is.Zero);
            Assert.That(rig.Storage.Count("RES-104"), Is.Zero);
            Assert.That(rig.Trade.ElonkoFlightLaps, Is.EqualTo(lowest == 3 ? 2 : 1));
            Assert.That(rig.Trade.TryCraft(VipOrder.Core), Is.False);
            Assert.That(rig.Trade.TryQueueBeforeSleep(), Is.False, "only one scene per evening");

            rig.Crew.Set(4, DayPhase.Evening);
            Assert.That(rig.Trade.TryQueueBeforeSleep(), Is.True);
            Assert.That(rig.Trade.TryFinishScene("fizzo-nhan"), Is.True);
            Assert.That(rig.Trade.TryFinishScene("fizzo-nhan"), Is.False);
            Assert.That(rig.Storage.Count(VipOrder.Core), Is.Zero);
            Assert.That(rig.Storage.Tally, Is.Zero);
            Assert.That(rig.Trade.Reputation, Is.EqualTo(15));
        }

        [Test]
        public void Craft_TrumboUsesTwoLiveThreeStarSamplesAndPays180()
        {
            using var rig = ReadyRig();
            Settle(rig);
            rig.Trade.TryFinishScene("fizzo-gap");
            rig.Crew.Set(4, DayPhase.Evening);
            Settle(rig);
            rig.Trade.TryFinishScene("dobu-gap");
            rig.Stock("RES-101", 4);
            rig.Storage.AddSpecimen(Sample("dead", "DL-G02", 0));
            rig.Storage.AddSpecimen(Sample("two", "DL-G02", 2));
            rig.Storage.AddSpecimen(Sample("keep", "DL-G05", 3));
            rig.Storage.AddSpecimen(Sample("first", "DL-G02", 3));
            Assert.That(rig.Trade.TryCraft(VipOrder.Sign), Is.False);
            Assert.That(rig.Storage.Count("RES-101"), Is.EqualTo(4));
            rig.Storage.AddSpecimen(Sample("second", "DL-G02", 3));
            rig.Storage.AddSpecimen(Sample("third", "DL-G02", 3));
            Assert.That(rig.Trade.TryCraft(VipOrder.Sign), Is.True);
            Assert.That(rig.Storage.Specimens.Select(sample => sample.Id), Is.EqualTo(new[] { "dead", "two", "keep", "third" }));
            Assert.That(rig.Storage.Count("RES-101"), Is.Zero);
            Assert.That(rig.Trade.PlanMenu(new[] { TradeRig.Line(VipOrder.Sign, 1) }).Verdict.IsOk, Is.False);
            rig.Crew.Set(5, DayPhase.Evening);
            Settle(rig);
            Assert.That(rig.Trade.TryFinishScene("dobu-nhan"), Is.True);
            Assert.That(rig.Storage.Count(VipOrder.Sign), Is.Zero);
            Assert.That(rig.Storage.Tally, Is.EqualTo(180));
            Assert.That(rig.Trade.Reputation, Is.EqualTo(15));
            Assert.That(rig.Trade.HasTrumboSign, Is.True);
        }

        [Test]
        public void Step_VisitUsesWebHashAndDoesNotChangeNormalRandomDraws()
        {
            Assert.That(PlayForVisit(false), Is.EqualTo(PlayForVisit(true)));
        }

        [Test]
        public void Step_VisitCooldownGatesBothGuestsThenLeastRecentGuestSpeaks()
        {
            using var rig = ReadyRig();
            Open(rig);
            var history = rig.Session.State.History;
            history.elonko.step = VipOrderStep.AwaitingCraft;
            history.trumbo.step = VipOrderStep.Complete;
            rig.Run(180f);
            Assert.That(history.elonko.visits, Is.EqualTo(1), "ties go to Elonko");
            rig.Trade.Step(300f);
            for (var day = 4; day <= 5; day++)
            {
                rig.Crew.Set(day, DayPhase.Evening);
                Open(rig);
                rig.Run(180f);
                Assert.That(history.trumbo.visits, Is.Zero, "cooldown on either guest blocks both");
                rig.Trade.Step(300f);
            }
            rig.Crew.Set(6, DayPhase.Evening);
            Open(rig);
            Assert.That(rig.RunUntil(() => rig.Trade.VisitingGuestId != null), Is.True);
            Assert.That(rig.Trade.VisitLineId, Is.EqualTo("VO_DOB_X1"));
            rig.Run(8.98f);
            Assert.That(rig.Trade.VisitLineId, Is.EqualTo("VO_DOB_X1"));
            rig.Run(0.02f);
            Assert.That(rig.Trade.VisitLineId, Is.Null);
        }

        [Test]
        public void Step_ServicePromptDelaysVisitAndDeliveryBlocksIt()
        {
            using var rig = ReadyRig();
            var presence = new ServicePrompt { HasServicePrompt = true };
            rig.Trade.Presence = presence;
            Open(rig);
            var history = rig.Session.State.History;
            history.elonko.step = VipOrderStep.AwaitingCraft;
            history.trumbo.step = VipOrderStep.AwaitingCraft;
            rig.Run(150f);
            Assert.That(rig.Trade.VisitLineId, Is.Null);
            presence.HasServicePrompt = false;
            rig.Run(0.02f);
            Assert.That(rig.Trade.VisitLineId, Is.EqualTo("VO_FIZ_C1"));
            rig.Trade.Step(300f);

            rig.Crew.Set(4, DayPhase.Evening);
            history.elonko.lastVisitSession = 0;
            history.trumbo.step = VipOrderStep.AwaitingDelivery;
            rig.Stock(VipOrder.Sign, 1);
            Open(rig);
            rig.Run(180f);
            Assert.That(rig.Trade.VisitLineId, Is.Null);
            Assert.That(history.elonko.visits, Is.EqualTo(1));
        }

        [Test]
        public void ApplyVipState_LateJoinSnapshotShowsCurrentVipState()
        {
            using var rig = ReadyRig();
            rig.Trade.ApplyVipState(new VipTradeSnapshot
            {
                PendingSceneId = "fizzo-nhan", VisitingGuestId = VipOrder.Trumbo, VisitLineId = "VO_DOB_X3",
                ElonkoFlightLaps = 2, IsCoreRecipeUnlocked = true, HasTrumboSign = true
            });
            Assert.That(rig.Trade.PendingSceneId, Is.EqualTo("fizzo-nhan"));
            Assert.That(rig.Trade.VisitLineId, Is.EqualTo("VO_DOB_X3"));
            Assert.That(rig.Trade.IsRecipeUnlocked(VipOrder.Core), Is.True);
            Assert.That(rig.Trade.ElonkoFlightLaps, Is.EqualTo(2));
            Assert.That(rig.Trade.HasTrumboSign, Is.True);
            rig.Trade.ApplyVipState(null);
            Assert.That(rig.Trade.PendingSceneId, Is.Null);
            Assert.That(rig.Trade.HasTrumboSign, Is.False);
        }

        [Test]
        public void Dialogue_AllScenesAndVisitVariantsHaveLinesInWebOrder()
        {
            var lines = TradeRig.Content.Dialogue;
            string[] Codes(string scene) => lines.Where(line => line.SceneId == scene).Select(line => line.LineId).ToArray();
            Assert.That(Codes("fizzo-gap"), Is.EqualTo(new[] {
                "VO_FIZ_01", "VO_LIN_F01", "VO_FIZ_02", "VO_FIZ_03", "VO_FIZ_04", "VO_FIZ_11", "VO_ING_F01" }));
            Assert.That(Codes("fizzo-loa"), Is.EqualTo(new[] {
                "VO_FIZ_01", "VO_LIN_F05", "VO_FIZ_02", "VO_FIZ_03", "VO_FIZ_04", "VO_FIZ_11", "VO_ING_F04" }));
            Assert.That(Codes("fizzo-nhan"), Is.EqualTo(new[] {
                "VO_FIZ_05", "VO_ING_F02", "VO_FIZ_06", "VO_ING_F03", "VO_LIN_F03",
                "VO_FIZ_07", "VO_LIN_F04", "VO_FIZ_08", "VO_FIZ_09", "VO_FIZ_10" }));
            Assert.That(Codes("dobu-gap"), Is.EqualTo(new[] {
                "VO_DOB_01", "VO_LIN_D01", "VO_DOB_02", "VO_DOB_03", "VO_ING_D01", "VO_DOB_04" }));
            Assert.That(Codes("dobu-loa"), Is.EqualTo(Codes("dobu-gap")));
            Assert.That(Codes("dobu-nhan"), Is.EqualTo(new[] {
                "VO_DOB_05", "VO_DOB_06", "VO_ING_D02", "VO_DOB_07", "VO_LIN_D02", "VO_DOB_08" }));
            var texts = new GameText(ProjectContent.Read("Text", "*.csv"));
            foreach (var guest in new[] { "FIZ", "DOB" })
            foreach (var stage in new[] { "C", "X" })
            for (var line = 1; line <= 3; line++)
            {
                Assert.That(texts.Has($"line.VO_{guest}_{stage}{line}"), Is.True);
            }
        }

        [Test]
        public void FinishScene_SoloMainSceneTakesTheEvening_DeliveryComesBackNextDay()
        {
            using var chapter = new ChapterRig();
            using var trade = ElonkoCoreCrafted(chapter);
            chapter.Day.Set(5, DayPhase.Evening);
            Assert.That(trade.TryQueueBeforeSleep(), Is.True);
            Assert.That(chapter.Story.PendingSceneId, Is.EqualTo("fizzo-nhan"));
            chapter.Story.QueueScene(StoryScenes.PerfectCatch);

            chapter.Requests.Send(new FinishSceneRequest { SceneId = StoryScenes.PerfectCatch });
            Assert.That(chapter.Story.PendingSceneId, Is.Null);

            chapter.Day.Set(6, DayPhase.Evening);
            Assert.That(trade.TryQueueBeforeSleep(), Is.True);
            Assert.That(chapter.Story.PendingSceneId, Is.EqualTo("fizzo-nhan"));
        }

        // Elonko's order is crafted on the evening of day 4; the delivery scene is the next one due.
        private static TradeService ElonkoCoreCrafted(ChapterRig chapter)
        {
            var trade = new TradeService(chapter.Requests, chapter.Content, chapter.Storage, chapter.Story,
                chapter.Day, chapter.Station, new SaveService(new MemorySaveStore()), () => chapter.Session,
                _ => new FixedRandom(), _ => new FixedRandom(), _ => new FixedRandom(), new TradeSettings());
            chapter.Story.VipTrade = () => trade;
            foreach (var room in new[] { GameIds.RoomMooring, GameIds.RoomWorkshop, GameIds.RoomComms, GameIds.RoomPort })
            {
                chapter.Cheat(DevCheat.RepairRoom, room);
            }
            chapter.Story.Reach(GameIds.MilestoneFirstOrder);
            chapter.Story.Reach(GameIds.MilestoneLinh);
            chapter.Day.Set(3, DayPhase.Evening);
            chapter.ReadScenes();
            chapter.Day.Set(4, DayPhase.Evening);
            chapter.Storage.Add("CGO-101", 1);
            chapter.Requests.Send(new OpenTradeRequest { Menu = new[] { TradeRig.Line("CGO-101", 1) } });
            Assert.That(trade.Session, Is.Not.Null);
            trade.Step(300f);
            Assert.That(chapter.ReadScenes(), Is.EqualTo(new[] { "fizzo-gap" }));
            chapter.Storage.AddSpecimen(Sample("eel", "DL-G05", 2));
            chapter.Storage.Add("RES-106", 3);
            chapter.Storage.Add("RES-104", 1);
            Assert.That(trade.TryCraft(VipOrder.Core), Is.True);
            return trade;
        }

        [Test]
        public void FinishScene_CrewDeliveryPaysOnceAndTheOtherReaderKeepsTheScene()
        {
            using var chapter = new ChapterRig();
            using var trade = ElonkoCoreCrafted(chapter);
            var guest = chapter.Session.Join(7);
            chapter.Day.Set(5, DayPhase.Evening);
            Assert.That(trade.TryQueueBeforeSleep(), Is.True);
            var scene = new FinishSceneRequest { SceneId = "fizzo-nhan" };
            var oldReputation = trade.Reputation;
            var oldCheckpoints = chapter.Checkpoints;

            chapter.Requests.Deliver(guest, scene);
            Assert.That(chapter.Storage.Count(VipOrder.Core), Is.Zero);
            Assert.That(trade.Reputation, Is.EqualTo(oldReputation + trade.Balance.VipRewardRp));
            Assert.That(chapter.Story.PendingSceneId, Is.EqualTo(scene.SceneId));
            var tallyAfterDelivery = chapter.Storage.Tally;

            chapter.Requests.Send(scene);
            chapter.Requests.Deliver(guest, scene);
            Assert.That(chapter.Story.PendingSceneId, Is.Null);
            Assert.That(chapter.Storage.Tally, Is.EqualTo(tallyAfterDelivery));
            Assert.That(trade.Reputation, Is.EqualTo(oldReputation + trade.Balance.VipRewardRp));
            Assert.That(chapter.Checkpoints, Is.EqualTo(oldCheckpoints + 1));
        }

        [Test]
        public void Requests_StoryWorkshopAndSleepUseTheSameVipProgress()
        {
            using var chapter = new ChapterRig();
            using var trade = new TradeService(chapter.Requests, chapter.Content, chapter.Storage, chapter.Story,
                chapter.Day, chapter.Station, new SaveService(new MemorySaveStore()), () => chapter.Session,
                _ => new FixedRandom(), _ => new FixedRandom(), _ => new FixedRandom(), new TradeSettings());
            chapter.Story.VipTrade = () => trade;
            chapter.Workshop.VipTrade = () => trade;
            chapter.Day.TryQueueBeforeSleep = trade.TryQueueBeforeSleep;
            foreach (var room in new[] { GameIds.RoomMooring, GameIds.RoomWorkshop, GameIds.RoomComms, GameIds.RoomPort })
            {
                chapter.Cheat(DevCheat.RepairRoom, room);
            }
            chapter.Story.Reach(GameIds.MilestoneFirstOrder);
            chapter.Story.Reach(GameIds.MilestoneLinh);
            chapter.Day.Set(3, DayPhase.Evening);
            chapter.ReadScenes();
            chapter.Day.Set(4, DayPhase.Evening);
            chapter.Storage.Add("CGO-101", 1);
            chapter.Requests.Send(new OpenTradeRequest { Menu = new[] { TradeRig.Line("CGO-101", 1) } });
            Assert.That(trade.Session, Is.Not.Null);
            trade.Step(300f);
            Assert.That(chapter.Story.PendingSceneId, Is.EqualTo("fizzo-gap"));
            chapter.Story.QueueScene(StoryScenes.PerfectCatch);
            chapter.Requests.Send(new FinishSceneRequest { SceneId = "fizzo-gap" });
            Assert.That(chapter.Workshop.IsRecipeUnlocked(VipOrder.Core), Is.False);
            Assert.That(chapter.ReadScenes(), Is.EqualTo(new[] { StoryScenes.PerfectCatch }));

            chapter.Day.Set(5, DayPhase.Evening);
            chapter.Sleep();
            Assert.That(chapter.Day.Day, Is.EqualTo(5));
            Assert.That(chapter.ReadScenes(), Is.EqualTo(new[] { "fizzo-loa" }));
            chapter.Storage.AddSpecimen(Sample("eel", "DL-G05", 2));
            chapter.Storage.Add("RES-106", 3);
            chapter.Storage.Add("RES-104", 1);
            Assert.That(chapter.Workshop.CheckCraft(VipOrder.Core, 2, true).Reason.Key, Is.EqualTo("workshop.one-special-order"));
            chapter.Requests.Send(new CraftRequest { RecipeId = VipOrder.Core, Count = 1 });
            Assert.That(chapter.Storage.Count(VipOrder.Core), Is.EqualTo(1));
            chapter.Sleep();
            Assert.That(chapter.Day.Day, Is.EqualTo(6));
            chapter.Day.Set(6, DayPhase.Evening);
            chapter.Sleep();
            Assert.That(chapter.Day.Day, Is.EqualTo(6));
            Assert.That(chapter.ReadScenes(), Is.EqualTo(new[] { "fizzo-nhan" }));
            Assert.That(trade.Reputation, Is.EqualTo(15));
        }

        private static int[] PlayForVisit(bool mayVisit)
        {
            using var rig = ReadyRig();
            rig.Crew.Flags.Add(StoryFlags.WasteDisposed);
            rig.Crew.Flags.Add(StoryFlags.FabricatorCooled);
            Open(rig);
            if (mayVisit)
            {
                rig.Session.State.History.elonko.step = VipOrderStep.AwaitingCraft;
                rig.Session.State.History.trumbo.step = VipOrderStep.AwaitingCraft;
            }
            rig.Run(143.72f);
            Assert.That(rig.Trade.VisitLineId, Is.Null);
            rig.Run(0.02f);
            Assert.That(rig.Trade.VisitLineId, Is.EqualTo(mayVisit ? "VO_FIZ_C1" : null));
            rig.Run(5.98f);
            Assert.That(rig.Trade.VisitLineId, Is.EqualTo(mayVisit ? "VO_FIZ_C1" : null));
            rig.Run(0.02f);
            Assert.That(rig.Trade.VisitLineId, Is.Null);
            return new[] { rig.Random.Calls, rig.ServiceRandom.Calls, rig.ProfessionRandom.Calls };
        }

        private static TradeRig ReadyRig()
        {
            var rig = new TradeRig();
            rig.Crew.Milestones.Add(GameIds.MilestoneLinh);
            return rig;
        }

        private static void Settle(TradeRig rig)
        {
            Open(rig);
            rig.Trade.Step(300f);
        }

        private static void Open(TradeRig rig, int portions = 20)
        {
            rig.Stock("CGO-101", 20);
            rig.OpenNormal(TradeRig.Line("CGO-101", portions));
            Assert.That(rig.Session, Is.Not.Null);
        }

        private static Specimen Sample(string id, string species, int quality)
        {
            return new Specimen { Id = id, SpeciesId = species, IsLive = quality > 0, Stars = quality };
        }

        private sealed class ServicePrompt : ITradePresence
        {
            public bool HasServicePrompt { get; set; }
            public void Enter() { }
            public void Leave() { }
            public void Step() { }
            public bool IsInReach(PlayerId sender, PortSpotKind kind, int index) => true;
            public bool IsLeakInReach(PlayerId sender, int dock, int leak) => true;
        }
    }
}
