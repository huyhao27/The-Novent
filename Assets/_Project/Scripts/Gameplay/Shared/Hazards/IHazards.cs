using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Hazards
{
    public interface IHazards
    {
        /// <summary>Hazards of the current space.</summary>
        IReadOnlyList<IHazard> Active { get; }
    }
}
