using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DevTools;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Station;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;

namespace Novent.Tests.Gameplay.Station
{
    public class StationServiceTests
    {
        private ChapterRig _rig;

        [SetUp]
        public void SetUp() => _rig = new ChapterRig();

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [TestCase(GameIds.RoomWorkshop, "room.locked.KH05")]
        [TestCase(GameIds.RoomComms, "room.locked.KH06")]
        [TestCase(GameIds.RoomPort, "room.locked.KH07")]
        [TestCase(GameIds.RoomEngine, "room.locked.ENG1")]
        [TestCase(GameIds.RoomMooring, "storage.not-enough")]
        [TestCase(StationRooms.Airlock, "station.already-working")]
        [TestCase("nope", "station.already-working")]
        [TestCase(null, "station.already-working")]
        public void CheckRepair_NewWorld_SaysWhy(string roomId, string reason)
        {
            Assert.That(_rig.Station.CheckRepair(roomId).Reason.Key, Is.EqualTo(reason));
            Assert.That(_rig.Texts.Has(reason), Is.True);
        }

        [Test]
        public void Repair_WithMaterials_PaysAndStartsTheRoom()
        {
            string repaired = null;
            EventBus<RoomRepairedEvent>.Subscribe(e => repaired = e.RoomId);
            _rig.Give(_rig.RepairCost(GameIds.RoomMooring));
            _rig.Give(new ItemAmount("RES-101", 1));

            _rig.Repair(GameIds.RoomMooring);
            _rig.Repair(GameIds.RoomMooring);

            Assert.That(repaired, Is.EqualTo(GameIds.RoomMooring));
            Assert.That(_rig.Station.IsWorking(GameIds.RoomMooring), Is.True);
            Assert.That(_rig.Storage.Count("RES-101"), Is.EqualTo(1));
            Assert.That(_rig.Checkpoints, Is.EqualTo(1));
        }

        [Test]
        public void Engine_WithRawInsteadOfComponents_IsNotRefinedForYou()
        {
            _rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneFirstOrder);
            _rig.Cheat(DevCheat.ReachMilestone, GameIds.MilestoneFirstCall);
            _rig.Give(
                new ItemAmount(GameIds.Valve, 1), new ItemAmount(GameIds.BossCore, 1),
                new ItemAmount("RES-101", 99), new ItemAmount("RES-103", 99));

            Assert.That(_rig.Station.CheckRepair(GameIds.RoomEngine).Reason.Key, Is.EqualTo("storage.not-enough"));
            Assert.That(_rig.Station.PlanRepair(GameIds.RoomEngine).Missing.Count, Is.EqualTo(2));
        }

        [Test]
        public void Engine_FirstOrderDone_RequiresBothPortRooms()
        {
            // The cheat would reach the earlier milestones too, the first call among them.
            _rig.Story.Reach(GameIds.MilestoneFirstOrder);
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomComms);
            _rig.Give(_rig.RepairCost(GameIds.RoomEngine));

            Assert.That(_rig.Station.CheckRepair(GameIds.RoomEngine).Reason.Key, Is.EqualTo("room.locked.ENG1"));
            CollectionAssert.DoesNotContain(_rig.Station.CaptureSnapshot().Repairable, GameIds.RoomEngine);
            _rig.Repair(GameIds.RoomEngine);
            Assert.That(_rig.Station.IsWorking(GameIds.RoomEngine), Is.False);

            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomPort);

            Assert.That(_rig.Station.CheckRepair(GameIds.RoomEngine).IsOk, Is.True);
            CollectionAssert.Contains(_rig.Station.CaptureSnapshot().Repairable, GameIds.RoomEngine);
        }

        [Test]
        public void CheckInside_OutOrTradingOrChoosing_IsRefused()
        {
            Assert.That(_rig.Access.CheckInside().IsOk, Is.True);

            _rig.Trade.IsOpen = true;
            Assert.That(_rig.Access.CheckInside().Reason.Key, Is.EqualTo("station.port-open"));
            _rig.Trade.IsOpen = false;

            _rig.Depart();
            Assert.That(_rig.Access.CheckInside().Reason.Key, Is.EqualTo("station.outside"));

            _rig.Cargo.ItemList.Add(new ItemAmount("RES-101", 2));
            _rig.Cargo.ItemList.Add(new ItemAmount("RES-102", 2));
            _rig.RunOutOfOxygen();
            Assert.That(_rig.Access.CheckInside().Reason.Key, Is.EqualTo("station.choose-first"));
        }

        [Test]
        public void DevCheat_RepairRoom_IgnoresCostAndMilestone()
        {
            _rig.Cheat(DevCheat.RepairRoom, GameIds.RoomEngine);

            Assert.That(_rig.Station.IsWorking(GameIds.RoomEngine), Is.True);
        }
    }
}
