using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.StationViews
{
    /// <summary>What a room's sign says.</summary>
    public readonly struct RoomStatus
    {
        private RoomStatus(RoomState state, TextRef note)
        {
            State = state;
            Note = note;
        }

        public RoomState State { get; }

        /// <summary>Empty when the room works.</summary>
        public TextRef Note { get; }

        public static RoomStatus Read(string roomId, IStation station, IStory story, IContentDatabase content,
            bool canOpenTrade = false)
        {
            if (station.IsWorking(roomId))
            {
                return new RoomStatus(RoomState.Working, default);
            }
            if (roomId == GameIds.RoomPort && canOpenTrade)
            {
                return new RoomStatus(RoomState.Working, new TextRef("stationviews.port.enter"));
            }
            // Asked here and not through CheckRepair, which also refuses for reasons that say nothing
            // about the room (somebody still outside).
            if (content.Rooms.TryGet(roomId, out var room) && room.RequiredMilestoneId != null
                && !story.HasReached(room.RequiredMilestoneId))
            {
                return new RoomStatus(RoomState.Locked, new TextRef(room.LockedReasonKey));
            }
            return station.PlanRepair(roomId).IsAffordable
                ? new RoomStatus(RoomState.Repairable, new TextRef("stationviews.state.repairable"))
                : new RoomStatus(RoomState.Broken, new TextRef("stationviews.state.broken"));
        }
    }
}
