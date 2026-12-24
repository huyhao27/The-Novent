using System.Collections.Generic;
using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>Every flyer of the running trip.</summary>
    public interface IFlyers
    {
        /// <summary>The local player's flyer; null between trips.</summary>
        IFlyer Local { get; }

        IReadOnlyList<IFlyer> All { get; }

        bool TryGet(PlayerId player, out IFlyer flyer);
    }
}
