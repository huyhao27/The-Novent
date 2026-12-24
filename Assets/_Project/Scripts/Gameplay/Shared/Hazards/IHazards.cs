using System.Collections.Generic;
using UnityEngine;

namespace Novent.Gameplay.Shared.Hazards
{
    public interface IHazards
    {
        /// <summary>Hazards of the current space.</summary>
        IReadOnlyList<IHazard> Active { get; }

        /// <summary>Velocity the blowing vents push a body with, u/s; zero outside every jet. Not a hit: it never breaks a hold.</summary>
        Vector2 FlowAt(Vector2 point, float radius);
    }
}
