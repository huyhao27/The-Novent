using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    public sealed class FakeFlyer : IFlyer
    {
        public PlayerId Owner { get; set; } = PlayerId.Local;
        public Vector2 Position { get; set; }
        public Vector2 PreviousPosition => Position;
        public Vector2 Velocity => Vector2.zero;
        public float Radius => 0.4f;
        public Vector2 Facing { get; set; } = Vector2.right;
        public FlyerState State { get; set; }
        public bool CanInteract { get; set; } = true;
        public bool IsDashing { get; set; }
        public bool IsInvulnerable => false;
        public float Oxygen { get; set; } = 100f;
        public float MaxOxygen => 330f;
        public float OxygenDrain => 1f;
        public float DashCooldownRemaining => 0f;
        public float DashCooldown => 1f;
        public string TowedPodId => null;
        public float BottleRestoreLeft { get; set; } = 82.5f;
        public int SpeedChanges { get; private set; }

        public bool TakeHit(in FlyerHit hit) => true;

        public float RestoreOxygen(float amount)
        {
            var added = Mathf.Min(amount, MaxOxygen - Oxygen, BottleRestoreLeft);
            Oxygen += added;
            BottleRestoreLeft -= added;
            return added;
        }

        public void Teleport(Vector2 position)
        {
            Position = position;
        }

        public void SetSpeedMultiplier(object source, float multiplier)
        {
            SpeedChanges++;
        }
    }
}
