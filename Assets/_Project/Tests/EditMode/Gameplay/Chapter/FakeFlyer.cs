using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Chapter
{
    public sealed class FakeFlyer : IFlyer, IRescueFlyer
    {
        public FakeFlyer(PlayerId owner)
        {
            Owner = owner;
        }

        public PlayerId Owner { get; }
        public Vector2 Position { get; set; }
        public bool CanInteract => true;
        public bool IsDashing => false;
        public Vector2 PreviousPosition => Position;
        public Vector2 Velocity => Vector2.zero;
        public float Radius => 0.4f;
        public Vector2 Facing => Vector2.right;
        public FlyerState State => FlyerState.Flying;
        public bool IsInvulnerable => false;
        public float Oxygen { get => (float)TankOxygen; set => TankOxygen = value; }
        public double TankOxygen { get; set; } = 100d;
        public float SilentSeconds { get; set; }
        public bool IsOxygenInfinite => false;
        public float SuffocationSeconds { get; private set; }
        public bool IsSuffocating => SuffocationSeconds > 0f;
        public float ProtectionSeconds { get; private set; }

        public void ApplyRescueTimers(float suffocationSeconds, float protectionSeconds)
        {
            SuffocationSeconds = suffocationSeconds;
            ProtectionSeconds = protectionSeconds;
        }

        public void ApplyCrewOxygen(in CrewOxygen snapshot)
        {
            Oxygen = snapshot.Oxygen;
            ApplyRescueTimers(snapshot.SuffocationSeconds, snapshot.ProtectionSeconds);
        }
        public float MaxOxygen => 330f;
        public float OxygenDrain => 1f;
        public float DashCooldownRemaining => 0f;
        public float DashCooldown => 1f;
        public string TowedPodId => null;
        public float BottleRestoreLeft => 0f;

        public bool TakeHit(in FlyerHit hit) => true;

        public float RestoreOxygen(float amount) => 0f;

        public void Teleport(Vector2 position) => Position = position;

        public void SetSpeedMultiplier(object source, float multiplier)
        {
        }
    }
}
