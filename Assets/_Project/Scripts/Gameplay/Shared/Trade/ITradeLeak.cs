using UnityEngine;

namespace Novent.Gameplay.Shared.Trade
{
    /// <summary>One hole in a hull, reached from the edge of the dock.</summary>
    public interface ITradeLeak
    {
        /// <summary>Where the worker has to be close to.</summary>
        Vector2 Stand { get; }

        /// <summary>Where it shows on the hull.</summary>
        Vector2 Mark { get; }

        bool IsSealed { get; }
    }
}
