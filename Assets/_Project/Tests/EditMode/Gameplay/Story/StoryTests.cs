using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Story;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Story
{
    public class StoryTests
    {
        private ChapterRig _rig;

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        private static Specimen Catch(int stars)
        {
            return new Specimen { Id = "a", SpeciesId = "DL-G01", IsLive = true, Stars = stars };
        }

        [Test]
        public void Needs_ListTheNextRepair_AndNothingWhileTheStoryHoldsItBack()
        {
            var guide = (IStationGuide)_rig.Story;

            Assert.That(guide.Needs, Is.Not.Empty);
            foreach (var need in guide.Needs)
            {
                Assert.That(need.Have, Is.InRange(0, need.Need));
            }

            // Mooring done: the workshop waits for Ingrid.
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomMooring);

            Assert.That(guide.Needs, Is.Empty);
        }

        [Test]
        public void Pod_TowedOnAFailedTrip_StaysInCinder()
        {
            _rig.Depart();
            EventBus<PodDeliveredEvent>.Publish(new PodDeliveredEvent(GameIds.PodIngrid));
            _rig.RunOutOfOxygen();
            _rig.Trip();

            Assert.That(_rig.Story.HasReached(GameIds.MilestoneIngrid), Is.False);
        }

        [Test]
        public void Pod_TowedHome_AnnouncesWhoWokeUp()
        {
            _rig.Rescue(GameIds.PodIngrid);

            Assert.That(_rig.Texts.Get(_rig.Notices[^1]), Is.EqualTo("Ingrid đã tỉnh. Đạt mốc: Người đầu tiên"));
        }

        [Test]
        public void PerfectCatch_FirstOneAfterIngridIsAwake_QueuesPraiseOnce()
        {
            _rig.Depart();
            _rig.Cargo.SpecimenList.Add(Catch(3));
            EventBus<PodDeliveredEvent>.Publish(new PodDeliveredEvent(GameIds.PodIngrid));
            _rig.FlyHome();
            Assert.That(_rig.ReadScenes(), Has.No.Member(StoryScenes.PerfectCatch), "Ingrid was still asleep");

            foreach (var stars in new[] { 2, 3, 3 })
            {
                _rig.Day.Set(_rig.Day.Day + 1, Novent.Gameplay.Shared.DayCycle.DayPhase.Morning);
                _rig.Depart();
                _rig.Cargo.SpecimenList.Add(Catch(stars));
                _rig.FlyHome();
            }

            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { StoryScenes.PerfectCatch }));
        }

        [Test]
        public void FirstCall_NeedsBothRooms()
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomPort);
            Assert.That(_rig.Story.HasReached(GameIds.MilestoneFirstCall), Is.False);

            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomComms);
            Assert.That(_rig.Story.HasReached(GameIds.MilestoneFirstCall), Is.True);
        }

        [Test]
        public void TradeEnded_NothingDelivered_DoesNotFinishTheOrder()
        {
            _rig.Sell(50, false);

            Assert.That(_rig.Story.HasReached(GameIds.MilestoneFirstOrder), Is.False);
        }

        [Test]
        public void FirstOrder_BeforeLinh_KeepsDrawingAcrossReloadAndQueuesTranslationOnRescue()
        {
            _rig.ReadScenes();
            _rig.Day.Set(1, DayPhase.Evening);
            _rig.Sell(10, true);

            Assert.That(_rig.Story.HasReached(GameIds.MilestoneFirstOrder), Is.True);
            Assert.That(_rig.Story.HasFlag(StoryFlags.TikkoDrawing), Is.True);
            Assert.That(_rig.ReadScenes(), Is.Empty);

            _rig = _rig.Reload();
            _rig.Sleep();
            _rig.Rescue(GameIds.PodLinh);
            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { StoryScenes.LinhAfterFirstOrder }));
        }

        [Test]
        public void FirstOrder_AfterLinh_QueuesSpokenSceneWithoutDrawing()
        {
            _rig.Story.Reach(GameIds.MilestoneLinh);
            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { "UI-05", "C1.6" }));

            _rig.Day.Set(1, DayPhase.Evening);
            _rig.Sell(10, true);
            Assert.That(_rig.Story.HasFlag(StoryFlags.TikkoDrawing), Is.False);
            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { "C1.8" }));
        }

        [Test]
        public void Restore_EarlyOrderFromOldSave_KeepsDrawingAndDropsUntranslatedScene()
        {
            _rig.Story.Restore(new StorySaveData
            {
                Milestones = { GameIds.MilestoneAwake, GameIds.MilestoneFirstOrder },
                Scenes = { "C1.8" }
            });

            Assert.That(_rig.Story.HasFlag(StoryFlags.TikkoDrawing), Is.True);
            Assert.That(_rig.ReadScenes(), Is.Empty);
        }

        [Test]
        public void PoweredDoorOpened_ThenTripLost_StaysPowered()
        {
            _rig.Depart();
            EventBus<DoorOpenedEvent>.Publish(new DoorOpenedEvent(GameIds.PoweredDoor));
            _rig = _rig.Reload();

            Assert.That(_rig.Story.HasFlag(StoryFlags.DoorPowered), Is.True);
        }

        [Test]
        public void BossDefeated_ThenTripLost_StaysDefeated()
        {
            _rig.Depart();
            EventBus<BossDefeatedEvent>.Publish(new BossDefeatedEvent(GameIds.Boss, default));
            _rig = _rig.Reload();

            Assert.That(_rig.Story.HasFlag(StoryFlags.BossDefeated), Is.True);
            Assert.That(_rig.Story.HasFlag(StoryFlags.BossLootHome), Is.False);
        }

        [Test]
        public void FinishScene_NotTheTopOne_IsIgnored()
        {
            _rig.Story.QueueScene(StoryScenes.PerfectCatch);

            _rig.Requests.Send(new FinishSceneRequest { SceneId = StoryScenes.PerfectCatch });
            _rig.Requests.Send(new FinishSceneRequest());

            Assert.That(_rig.ReadScenes(), Is.EqualTo(new[] { "UI-05", StoryScenes.PerfectCatch }));
        }

        [Test]
        public void QueueScene_WithoutLines_IsSkipped()
        {
            _rig.ReadScenes();

            _rig.Story.QueueScene("no-such-scene");

            Assert.That(_rig.Story.PendingSceneId, Is.Null);
        }

        [Test]
        public void FinishChapter_BeforeTheEnd_IsIgnored()
        {
            _rig.Requests.Send(new FinishChapterRequest());

            Assert.That(_rig.Story.HasFlag(StoryFlags.ChapterEndSeen), Is.False);
        }

        [Test]
        public void Objective_EngineParts_CountsCargoOutside()
        {
            _rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            foreach (var room in new[] { GameIds.RoomMooring, GameIds.RoomWorkshop, GameIds.RoomComms, GameIds.RoomPort })
            {
                _rig.Cheat(DevCheat.RepairRoom, room);
            }
            _rig.Give(new ItemAmount(GameIds.Valve, 1), new ItemAmount("COM-103", 8), new ItemAmount("COM-101", 5));
            Assert.That(_rig.ObjectiveText, Is.EqualTo(
                "Lắp động cơ, còn thiếu: lõi của Scrapmaw (khu sâu Cinder), Tấm thép nén 5/8"));

            _rig.Depart();
            _rig.Cargo.ItemList.Add(new ItemAmount(GameIds.BossCore, 1));
            Assert.That(_rig.ObjectiveText, Is.EqualTo(
                "Lắp động cơ, còn thiếu: Tấm thép nén 5/8. Mang đồ trong Cargo về trạm"));

            _rig.Cargo.ItemList.Add(new ItemAmount("COM-101", 3));
            Assert.That(_rig.ObjectiveText, Is.EqualTo("Mang đồ trong Cargo về trạm để lắp động cơ"));

            _rig.FlyHome();
            Assert.That(_rig.ObjectiveText, Is.EqualTo("Sửa Động cơ giai đoạn 1"));
        }

        [Test]
        public void Guest_EventsFromTheHost_DoNotMoveTheStory()
        {
            _rig.Session.IsHost = false;

            EventBus<RoomRepairedEvent>.Publish(new RoomRepairedEvent(GameIds.RoomMooring));
            EventBus<TradeEndedEvent>.Publish(new TradeEndedEvent(10, 0, true));

            Assert.That(_rig.Story.CurrentMilestoneId, Is.EqualTo(GameIds.MilestoneAwake));
        }

        [Test]
        public void Restore_ExistingWorld_ReplaysNoMilestone()
        {
            _rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneIngrid);
            var save = _rig.Capture();
            var replayed = new List<string>();
            EventBus<MilestoneReachedEvent>.Subscribe(e => replayed.Add(e.MilestoneId));

            _rig.Story.Restore(save.Story);

            Assert.That(replayed, Is.Empty);
            Assert.That(_rig.Story.CurrentMilestoneId, Is.EqualTo(GameIds.MilestoneIngrid));
        }
    }
}
