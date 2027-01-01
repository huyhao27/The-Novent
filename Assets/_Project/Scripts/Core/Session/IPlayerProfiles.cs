using System.Collections.Generic;

namespace Novent.Core.Session
{
    /// <summary>Save identities that survive changes to connection ids.</summary>
    public interface IPlayerProfiles
    {
        string ProfileOf(PlayerId player);

        /// <summary>Players the host has approved, including those receiving their initial scene state.</summary>
        IEnumerable<PlayerId> ApprovedPlayers => null;
    }
}
