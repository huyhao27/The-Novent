using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.UI.Fakes
{
    internal sealed class FakeDiver : IFlyer
    {
        public float Oxygen { get; set; } = 100f;
        public float MaxOxygen { get; set; } = 100f;
        public float OxygenDrain { get; set; } = 1f;
        public int OxygenDrainMarks { get; set; }
        public string TowedPodId { get; set; }

        public PlayerId Owner => PlayerId.Local;
        public Vector2 Position { get; set; }
        public bool CanInteract => true;
        public bool IsDashing => false;
        public Vector2 PreviousPosition => default;
        public Vector2 Velocity => default;
        public float Radius => 0.5f;
        public Vector2 Facing => Vector2.right;
        public FlyerState State => FlyerState.Flying;
        public bool IsInvulnerable => false;
        public float DashCooldownRemaining => 0f;
        public float DashCooldown => 1f;
        public float BottleRestoreLeft => 0f;

        public bool TakeHit(in FlyerHit hit)
        {
            return false;
        }

        public float RestoreOxygen(float amount)
        {
            return 0f;
        }

        public void Teleport(Vector2 position)
        {
        }
    }
}
