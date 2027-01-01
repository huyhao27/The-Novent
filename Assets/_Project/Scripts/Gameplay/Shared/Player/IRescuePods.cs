using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Player
{
    public interface IRescuePods
    {
        /// <summary>Pods still out there this trip.</summary>
        IReadOnlyList<IRescuePod> All { get; }

        void DeliverDocked() { }
    }
}
