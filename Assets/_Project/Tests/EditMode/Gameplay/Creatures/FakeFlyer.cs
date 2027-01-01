using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    /// <summary>A player that stays where the test puts it and records its hits, with the real post-hit protection.</summary>
    internal sealed class FakeFlyer : IFlyer
    {
        private float _protectedUntil;

        public FakeFlyer(ulong id, Vector2 position)
        {
            Owner = new PlayerId(id);
            Position = position;
        }

        public PlayerId Owner { get; }
        public Vector2 Position { get; set; }
        public bool IsInvulnerable { get; set; }
        public float SuffocationSeconds { get; set; }

        public float Oxygen { get; set; } = 330f;
        public float Radius => 0.4f;

        /// <summary>Set by the test world before each step.</summary>
        public float Time { get; set; }

        /// <summary>Damage is 0 for hits that landed during the protection.</summary>
        public List<(float Time, FlyerHit Hit)> Hits { get; } = new();

        public bool CanInteract => true;
        public bool IsDashing => false;
        public Vector2 PreviousPosition => Position;
        public Vector2 Velocity => Vector2.zero;
        public Vector2 Facing => Vector2.right;
        public FlyerState State => FlyerState.Flying;
        public float MaxOxygen => 330f;
        public float OxygenDrain => 0f;
        public float DashCooldownRemaining => 0f;
        public float DashCooldown => 0f;
        public string TowedPodId => null;
        public float BottleRestoreLeft => 0f;

        public bool TakeHit(in FlyerHit hit)
        {
            if (IsInvulnerable)
            {
                return false;
            }
            var landed = hit;
            if (Time < _protectedUntil - 1e-3f)
            {
                landed.OxygenDamage = 0f;
            }
            else
            {
                _protectedUntil = Time + hit.InvulnerableSeconds;
            }
            Hits.Add((Time, landed));
            return true;
        }

        public float RestoreOxygen(float amount) => 0f;

        public void Teleport(Vector2 position) => Position = position;

        public void SetSpeedMultiplier(object source, float multiplier)
        {
        }
    }
}
