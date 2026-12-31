using UnityEngine;

namespace Novent.Gameplay.Shared.Creatures
{
    /// <summary>Scrapmaw's state for its view and HUD. Its body and anchors are ICreature targets.</summary>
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

        /// <summary>Staggered after a charge into a wall or the room pillar.</summary>
        bool IsStunned { get; }

        /// <summary>The energy core of the room, which the boss can be lured to.</summary>
        Vector2 RoomCorePosition { get; }

        float BodyRadius => 0f;

        float AnchorBreakRestRemaining => 0f;

        int CoreCracks => 0;

        bool IsRebounding => false;

        /// <summary>Last ram contact in this attempt, including the incoming direction and obstacle.</summary>
        BossImpact? LastImpact => null;

        float RoomCoreRange { get; }

        /// <summary>Charged: it blasts as soon as the boss comes close.</summary>
        bool IsRoomCoreReady { get; }

        /// <summary>The blast being wound up or going off, for its warning shape; null = none.</summary>
        AttackView? RoomCoreAttack { get; }
    }
}
