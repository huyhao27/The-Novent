using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>Where the network layer reads this machine's player and hands over the others.</summary>
    public interface ICrewMirror
    {
        CrewSample ReadLocal();

        /// <summary>Everyone else in the session, as last heard; whoever is missing is gone.</summary>
        void Apply(IReadOnlyList<CrewSample> others);
    }
}
