using Novent.Gameplay.Shared.Map;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>
    /// A module that takes part in trips. Expedition calls every participant in Order (see
    /// SimulationOrder) and knows none of them, so a feature joins trips by registering itself.
    /// </summary>
    public interface ITripParticipant
    {
        int Order { get; }

        /// <summary>Build this trip's state. Earlier participants are ready.</summary>
        void BeginTrip(TripContext trip);

        /// <summary>The crew arrived in a space, also right after BeginTrip.</summary>
        void EnterScene(MapScene scene);

        void EndTrip();
    }
}
