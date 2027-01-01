using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Station
{
    public interface IStationReach
    {
        bool IsInReach(PlayerId player, string roomId);
    }
}
