using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Expedition
{
    public interface ISyncedStationOxygen : IStationOxygen
    {
        void ApplySnapshot(IReadOnlyList<StationOxygenState> snapshot);
    }
}
