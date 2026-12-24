using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Gear
{
    /// <summary>Tools and Cargo of the local player, and drops everyone sees.</summary>
    public interface IGear
    {
        /// <summary>Null between trips.</summary>
        ICargo Cargo { get; }

        /// <summary>Null between trips.</summary>
        IToolbelt Belt { get; }

        IReadOnlyList<GroundDrop> Drops { get; }
    }
}
