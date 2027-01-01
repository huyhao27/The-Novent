using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Station
{
    /// <summary>
    /// Whether the crew is in the station and free to act: nobody is out, the port is closed and a
    /// failed trip has nothing left to choose. Every station action asks this first.
    /// </summary>
    public interface IStationAccess
    {
        Verdict CheckInside();

        Verdict CheckInside(PlayerId player, string roomId = null) => CheckInside();
    }
}
