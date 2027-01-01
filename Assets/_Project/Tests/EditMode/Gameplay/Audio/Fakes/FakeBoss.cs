using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using UnityEngine;

namespace Novent.Tests.Gameplay.Audio
{
    internal sealed class FakeBoss : IBoss
    {
        public string Id => GameIds.Boss;

        public Vector2 Position => Vector2.zero;

        public bool IsFighting { get; set; }

        public int Phase { get; set; } = 1;

        public int AnchorsLeft { get; set; } = 3;

        public bool IsCoreOpen { get; set; }

        public float CoreOpenRemaining => 0f;

        public bool IsStunned => false;

        public Vector2 RoomCorePosition => Vector2.zero;

        public float RoomCoreRange => 1f;

        public bool IsRoomCoreReady => false;

        public AttackView? RoomCoreAttack { get; set; }
    }
}
