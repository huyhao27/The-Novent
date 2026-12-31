using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Trade;

namespace Novent.UI.Flow
{
    /// <summary>Picks the screen of a station room from its state.</summary>
    public sealed class RoomDoor
    {
        private readonly IStation _station;
        private readonly ITrade _trade;

        public RoomDoor(IStation station, ITrade trade)
        {
            _station = station ?? throw new ArgumentNullException(nameof(station));
            _trade = trade ?? throw new ArgumentNullException(nameof(trade));
        }

        public RoomScreen Open(string roomId, out TextRef message)
        {
            message = default;
            switch (roomId)
            {
                case StationRooms.CryoPods:
                    return RoomScreen.Sleep;
                case StationRooms.Airlock:
                    return RoomScreen.Airlock;
                case StationRooms.Storage:
                    return RoomScreen.Storage;
            }
            // A broken port still trades from one berth in the evening (G79).
            if (!_station.IsWorking(roomId) && !(roomId == GameIds.RoomPort && _trade.CheckOpen().IsOk))
            {
                return RoomScreen.Repair;
            }
            switch (roomId)
            {
                case GameIds.RoomWorkshop:
                    return RoomScreen.Workshop;
                case GameIds.RoomComms:
                    return RoomScreen.Shop;
                case GameIds.RoomPort:
                    var open = _trade.CheckOpen();
                    message = open.Reason;
                    return open.IsOk ? RoomScreen.Evening : RoomScreen.Message;
                case GameIds.RoomMooring:
                    message = new TextRef("ui.room.mooring-open");
                    return RoomScreen.Message;
                default:
                    message = new TextRef("ui.repair.done");
                    return RoomScreen.Message;
            }
        }
    }
}
