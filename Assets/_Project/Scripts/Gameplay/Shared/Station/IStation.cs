using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Gameplay.Shared.Station
{
    /// <summary>Station Ember's rooms. Shared, saved.</summary>
    public interface IStation
    {
        bool IsWorking(string roomId);

        Verdict CheckRepair(string roomId);

        /// <summary>What the repair takes and what is missing.</summary>
        MaterialPlan PlanRepair(string roomId);
    }
}
