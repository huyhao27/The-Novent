using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Station;
using Novent.Tests.UI.Fakes;
using Novent.UI.Flow;
using NUnit.Framework;

namespace Novent.Tests.UI
{
    public class RoomDoorTests
    {
        private FakeStation _station;
        private FakePort _port;
        private RoomDoor _door;

        [SetUp]
        public void SetUp()
        {
            _station = new FakeStation();
            _port = new FakePort();
            _door = new RoomDoor(_station, _port);
        }

        [TestCase(StationRooms.CryoPods, RoomScreen.Sleep)]
        [TestCase(StationRooms.Airlock, RoomScreen.Airlock)]
        [TestCase(StationRooms.Storage, RoomScreen.Storage)]
        public void Open_RoomThatAlwaysWorks_OpensItsScreen(string roomId, RoomScreen expected)
        {
            Assert.That(_door.Open(roomId, out _), Is.EqualTo(expected));
        }

        [TestCase(GameIds.RoomWorkshop, RoomScreen.Workshop)]
        [TestCase(GameIds.RoomComms, RoomScreen.Shop)]
        [TestCase(GameIds.RoomPort, RoomScreen.Evening)]
        public void Open_RepairableRoom_IsRepairUntilItWorks(string roomId, RoomScreen working)
        {
            _port.OpenVerdict = Verdict.No("trade.open.notEvening");
            Assert.That(_door.Open(roomId, out _), Is.EqualTo(RoomScreen.Repair));

            _port.OpenVerdict = Verdict.Ok;
            _station.Working.Add(roomId);
            Assert.That(_door.Open(roomId, out _), Is.EqualTo(working));
        }

        [Test]
        public void Open_BrokenPortAtTradingHour_OpensTheEvening()
        {
            Assert.That(_door.Open(GameIds.RoomPort, out _), Is.EqualTo(RoomScreen.Evening));
        }

        [Test]
        public void Open_PortOutsideTradingHour_SaysWhy()
        {
            _station.Working.Add(GameIds.RoomPort);
            _port.OpenVerdict = Verdict.No("trade.open.notEvening");

            Assert.That(_door.Open(GameIds.RoomPort, out var message), Is.EqualTo(RoomScreen.Message));
            Assert.That(message.Key, Is.EqualTo("trade.open.notEvening"));
        }
    }
}
