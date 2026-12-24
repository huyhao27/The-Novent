using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Gear
{
    /// <summary>Host only: the host keeps every player's Cargo, so it can settle pickups and drops.</summary>
    public interface IGearAuthority : IGear
    {
        /// <summary>Null when that player is not on the trip.</summary>
        ICargo CargoOf(PlayerId player);
    }
}
