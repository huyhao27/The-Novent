using UnityEngine;

namespace Novent.Gameplay.Shared.Creatures
{
    /// <summary>Scrapmaw's state for its view and HUD. Its anchors and core are ICreature targets.</summary>
    public interface IBoss
    {
        string Id { get; }

        Vector2 Position { get; }

        /// <summary>False until someone enters its room.</summary>
        bool IsFighting { get; }

        /// <summary>1 = anchors up, 2 = loose.</summary>
        int Phase { get; }

        int AnchorsLeft { get; }

        /// <summary>The core can be hit now.</summary>
        bool IsCoreOpen { get; }

        float CoreOpenRemaining { get; }
    }
}
