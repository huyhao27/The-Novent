using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Player;

namespace Novent.Gameplay.Shared.Expedition
{
    /// <summary>The running trip and the last report.</summary>
    public interface IExpedition
    {
        /// <summary>Null when nobody is out.</summary>
        TripContext Current { get; }

        /// <summary>What departing now would fly: the same seed and phase.</summary>
        TripContext NextTrip => null;

        /// <summary>Seconds since departure.</summary>
        float Elapsed { get; }

        /// <summary>Null before the first trip and after a night's sleep.</summary>
        TripResult LastResult { get; }

        TripResult PendingCrewChoice => null;

        bool HasCrewChoiceDeadline => false;

        bool IsWaitingForCrewReport => false;

        /// <summary>Whether that player has already flown home from the running trip.</summary>
        bool IsHome(PlayerId player);

        bool IsCrewTrip => false;

        bool IsFlying(PlayerId player) => true;

        PlayerId? ShareTarget(IFlyer donor) => null;

        bool TryReadCrewOxygen(PlayerId player, out CrewOxygen oxygen)
        {
            oxygen = default;
            return false;
        }

        Verdict CheckDepart();

        void AddParticipant(ITripParticipant participant);

        void RemoveParticipant(ITripParticipant participant);
    }
}
