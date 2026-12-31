using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Expedition
{
    public interface IStationOxygen
    {
        float PumpFullSeconds { get; }
        StationOxygenState OxygenOf(PlayerId player);
        Verdict CheckPump(bool departWhenFull);
    }
}
