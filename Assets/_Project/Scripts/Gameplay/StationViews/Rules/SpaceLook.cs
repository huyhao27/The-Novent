using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// The two looks of a space, by their ids in SceneLight.csv and among the paintings. A room can work and still look broken:
    /// the quarters are only cosy once everybody is home.
    /// </summary>
    public sealed class SpaceLook
    {
        private const string BrokenMark = "-hong";
        private const string RepairedMark = "-da-sua";
        private const string BrokenPainting = "-broken";
        private const string RepairedPainting = "-repaired";

        // Ids of the design tables that differ from the room's own.
        private const string HubPlace = "HUB";
        private const string EnginePlace = "KH13";

        private readonly string _spaceId;
        private readonly string _place;

        public SpaceLook(string spaceId)
        {
            _spaceId = spaceId;
            _place = spaceId == StationLayoutSettings.Hub ? HubPlace : spaceId == GameIds.RoomEngine ? EnginePlace : spaceId;
            BrokenId = _place + BrokenMark;
            RepairedId = _place + RepairedMark;
        }

        public string BrokenId { get; }

        public string RepairedId { get; }

        public string IdOf(bool isRepaired)
        {
            return isRepaired ? RepairedId : BrokenId;
        }

        /// <summary>The painting of a look, by its id in Resources/Painted.</summary>
        public string PaintingOf(bool isRepaired)
        {
            return _place + (isRepaired ? RepairedPainting : BrokenPainting);
        }

        public bool IsRepaired(IStation station, IStory story)
        {
            switch (_spaceId)
            {
                case StationLayoutSettings.Hub:
                    return station.IsWorking(GameIds.RoomWorkshop);
                case StationRooms.CryoPods:
                    return story.HasReached(GameIds.MilestoneIngrid) && story.HasReached(GameIds.MilestoneLinh);
                case StationRooms.Airlock:
                case StationRooms.Storage:
                    return true;
                default:
                    return station.IsWorking(_spaceId);
            }
        }
    }
}
