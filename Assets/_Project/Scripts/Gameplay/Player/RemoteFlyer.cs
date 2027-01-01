using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// The remote flyer pose, with an authoritative tank on the host during a crew trip.
    /// </summary>
    public sealed class RemoteFlyer : IFlyer, IRemoteBody, IRescueFlyer, ICrewFlyer
    {
        private readonly RemoteTrack _track = new();
        private readonly float _radius;
        private CrewSample _last;
        private OxygenTank _tank;
        private FlyerStats _stats;
        private CrewOxygen? _snapshot;
        private float _suffocationSeconds;
        private float _rescueProtection;
        private float _hitShield;
        private float _dashCooldown;
        private float _dashProtection;

        internal void OwnTank(FlyerStats stats, PlayerNumbers numbers)
        {
            _stats = stats;
            _tank = new OxygenTank(Owner, stats.MaxOxygen, numbers);
        }

        public bool HasHostTank => _tank != null;

        public bool UsesHostOxygen => HasHostTank || _snapshot.HasValue;

        public bool IsOutside { get; private set; } = true;

        public void Board() => IsOutside = false;

        public double TankOxygen { get => _tank.Exact; set => _tank.Exact = value; }

        public bool IsOxygenInfinite => false;

        public float SuffocationSeconds => _tank == null ? _snapshot?.SuffocationSeconds ?? 0f : _suffocationSeconds;

        public bool IsSuffocating => SuffocationSeconds > 0f;

        public void ApplyRescueTimers(float suffocationSeconds, float protectionSeconds)
        {
            _suffocationSeconds = suffocationSeconds;
            _rescueProtection = protectionSeconds;
        }

        public void ApplyCrewOxygen(in CrewOxygen snapshot)
        {
            _snapshot = snapshot;
        }

        public RemoteFlyer(PlayerId owner, float radius)
        {
            Owner = owner;
            _radius = radius;
        }

        public PlayerId Owner { get; }

        public Vector2 Position => _track.Position;

        public Vector2 RequestPosition => _tank == null ? Position : _last.Position;

        public Vector2 PreviousPosition => _track.PreviousPosition;

        public Vector2 Velocity => _last.Velocity;

        public float Radius => _radius;

        public Vector2 Facing => _last.Facing;

        public FlyerState State => _last.State;

        public bool CanInteract => IsOutside && !IsSuffocating && (_tank != null || _last.CanInteract);

        public bool IsDashing => !IsSuffocating && _last.IsDashing;

        public float SilentSeconds { get; private set; }

        public bool IsDrilling => _last.IsDrilling;

        public bool HasDrillBitten => _last.HasDrillBitten;

        public float? RecallProgress => _last.IsRecalling ? Mathf.Clamp01(_last.RecallProgress) : null;

        public bool IsInvulnerable => !IsOutside || IsSuffocating || (_tank != null
            ? _rescueProtection > 0f || _dashProtection > 0f
            : _last.IsInvulnerable || _snapshot is { ProtectionSeconds: > 0f });

        public float Oxygen => _tank?.Current ?? _snapshot?.Oxygen ?? _last.Oxygen;

        public float MaxOxygen => _tank?.Capacity ?? _last.MaxOxygen;

        public float OxygenDrain => 0f;

        public float DashCooldownRemaining => 0f;

        public float DashCooldown => 0f;

        public string TowedPodId => _last.TowedPod;

        public float BottleRestoreLeft => _tank?.BottleRestoreLeft ?? 0f;

        public string CharacterId => CharacterRoster.At(_last.Character);

        public string ToolId => _last.Tool;

        public int ToolLevel => _last.ToolLevel;

        public Vector2 Aim => _last.Aim;

        public bool IsAiming => _last.IsAiming;

        public bool TakeHit(in FlyerHit hit)
        {
            if (_tank == null || IsInvulnerable || _tank.IsEmpty)
            {
                return false;
            }
            if (hit.IsHazard || _hitShield <= 0f)
            {
                _tank.Drain(hit.OxygenDamage * _stats.DamageMultiplier);
                if (!hit.IsHazard)
                {
                    _hitShield = hit.InvulnerableSeconds;
                }
            }
            EventBus<PlayerHitEvent>.Publish(new PlayerHitEvent(Owner, hit));
            return true;
        }

        public float RestoreOxygen(float amount)
        {
            return CanInteract ? _tank?.RestoreFromBottle(amount) ?? 0f : 0f;
        }

        internal void RestoreFromCache(float amount)
        {
            if (CanInteract)
            {
                _tank?.Restore(amount);
            }
        }

        public void Teleport(Vector2 position)
        {
        }

        public void Hear(in CrewSample sample, PlayerNumbers numbers = null)
        {
            var dashed = _last.IsFlying && !_last.IsDashing && sample.IsDashing;
            var cancelledRecall = _last.IsFlying && _last.RecallCancellations != sample.RecallCancellations;
            if (_tank != null && sample.IsDashing && !_last.IsDashing && CanInteract
                && _dashCooldown <= 0f && _tank.Current > numbers.DashOxygenCost)
            {
                _dashCooldown = _stats.DashCooldown;
                _dashProtection = numbers.DashInvulnerableSeconds;
                _tank.Drain(numbers.DashOxygenCost);
            }
            _last = sample;
            SilentSeconds = 0f;
            _track.Hear(sample.Position, sample.Velocity);
            if (dashed)
            {
                EventBus<PlayerDashedEvent>.Publish(new PlayerDashedEvent(Owner, Facing));
            }
            if (cancelledRecall)
            {
                EventBus<RecallCancelledEvent>.Publish(new RecallCancelledEvent(Owner, sample.Position));
            }
        }

        public void Step(float deltaTime)
        {
            SilentSeconds += deltaTime;
            _track.Step(deltaTime);
        }

        internal void StepTank(float deltaTime, PlayerNumbers numbers, MapScene scene, bool isTowing)
        {
            if (_tank == null || IsSuffocating || _tank.IsEmpty || SilentSeconds > CrewOxygen.SilenceSeconds)
            {
                return;
            }
            _dashCooldown -= deltaTime;
            _dashProtection -= deltaTime;
            _hitShield -= deltaTime;
            if (!TripCut.HoldsPlayer)
            {
                var distance = LocalFlyer.DistanceMultiplier(RequestPosition, scene?.AirlockPoint,
                    numbers.OxygenByDistance, _stats.DistanceOxyReduction);
                var drain = numbers.OxygenPerSecond * distance * numbers.EnvironmentMultiplier
                    * (isTowing ? numbers.TowOxygenMultiplier : 1f);
                _tank.Drain((double)drain * deltaTime);
            }
        }
    }
}
