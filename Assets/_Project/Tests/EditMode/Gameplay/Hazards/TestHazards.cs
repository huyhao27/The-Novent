using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Hazards;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Hazards
{
    /// <summary>The three hazards of chapter 1 with their design numbers; a new instance on every read.</summary>
    internal static class TestHazards
    {
        public static HazardProfile Debris => new()
        {
            Id = "H01", IsDrifting = true, HalfWidth = 1f, WarningSeconds = 1.5f, MoveSpeed = 2f,
            OxygenDamage = 8f, PushSpeed = 4f, HitIntervalSeconds = 2f
        };

        public static HazardProfile Cable => new()
        {
            Id = "H02", HalfWidth = 0.25f, WarningSeconds = 1f, ActiveSeconds = 1.5f, RestSeconds = 3.5f,
            OxygenDamage = 12f, StunSeconds = 0.5f, HitIntervalSeconds = 5f, MaxHitsPerActivation = 1
        };

        public static HazardProfile Vent => new()
        {
            Id = "H03", IsFlow = true, HalfWidth = 1.5f, WarningSeconds = 1f, ActiveSeconds = 3f, RestSeconds = 3f,
            PushSpeed = 3.2f, HitIntervalSeconds = 1f
        };

        public static Dictionary<string, HazardProfile> All => new()
        {
            { "H01", Debris }, { "H02", Cable }, { "H03", Vent }
        };
    }

    internal sealed class TargetFlyer : IFlyer
    {
        public readonly List<FlyerHit> Hits = new();

        public PlayerId Owner => PlayerId.Local;

        public Vector2 Position { get; set; }

        public Vector2 PreviousPosition => Position;

        public Vector2 Velocity => Vector2.zero;

        public float Radius => 0.4f;

        public Vector2 Facing => Vector2.right;

        public FlyerState State => FlyerState.Flying;

        public bool CanInteract => true;

        public bool IsDashing => false;

        public bool IsInvulnerable { get; set; }

        public float Oxygen => 330f;

        public float MaxOxygen => 330f;

        public float OxygenDrain => 1f;

        public float DashCooldownRemaining => 0f;

        public float DashCooldown => 0f;

        public string TowedPodId => null;

        public float BottleRestoreLeft => 0f;

        public bool TakeHit(in FlyerHit hit)
        {
            Hits.Add(hit);
            return true;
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

    internal sealed class SoloFlyers : IFlyers
    {
        public IFlyer Local { get; set; }

        public IReadOnlyList<IFlyer> All => Local == null ? Array.Empty<IFlyer>() : new[] { Local };

        public bool TryGet(PlayerId player, out IFlyer flyer)
        {
            flyer = Local;
            return flyer != null && flyer.Owner == player;
        }
    }
}
