using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Audio
{
    /// <summary>The local player outside, and the only one.</summary>
    internal sealed class FakeFlyer : IFlyer, IFlyers
    {
        public PlayerId Owner { get; set; } = PlayerId.Local;

        public IFlyer Other { get; set; }
        public bool IsDrilling { get; set; }
        public bool HasDrillBitten { get; set; }

        public Vector2 Position { get; set; }

        public Vector2 PreviousPosition => Position;

        public bool CanInteract => true;

        public bool IsDashing => false;

        public Vector2 Velocity { get; set; }

        public Vector2 OwnVelocity { get; set; }

        public bool IsBraking { get; set; }

        public float Radius => 0.3f;

        public Vector2 Facing => Vector2.right;

        public FlyerState State => FlyerState.Flying;

        public bool IsInvulnerable => false;

        public float Oxygen { get; set; } = 100f;

        public float MaxOxygen => 100f;

        public float OxygenDrain => 0f;

        public float DashCooldownRemaining => 0f;

        public float DashCooldown => 1f;

        public string TowedPodId => null;

        public float BottleRestoreLeft => 0f;

        public IFlyer Local => this;

        public IReadOnlyList<IFlyer> All => Other == null ? new IFlyer[] { this } : new[] { this, Other };

        public bool TryGet(PlayerId player, out IFlyer flyer)
        {
            flyer = player == Owner ? this : Other?.Owner == player ? Other : null;
            return flyer != null;
        }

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
            Position = position;
        }
    }
}
