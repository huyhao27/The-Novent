using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Creatures
{
    /// <summary>Driftlife of the running trip. The host owns HP, state and capture.</summary>
    public interface ICreatures
    {
        /// <summary>Living creatures and boss parts in the current space.</summary>
        IReadOnlyList<ICreature> Active { get; }

        bool TryGet(string id, out ICreature creature);

        /// <summary>Null when the boss is not in this space or already beaten.</summary>
        IBoss Boss { get; }

        /// <summary>The defeat that can open a local camera shot. Late arrivals do not replay it.</summary>
        UnityEngine.Vector2? BossFall => null;

        /// <summary>The host's death position, including for a late arrival drawing the resting corpse.</summary>
        UnityEngine.Vector2? BossDeathPosition => BossFall;
    }
}
