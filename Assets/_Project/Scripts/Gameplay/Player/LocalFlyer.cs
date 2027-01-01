using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Flow;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// The player of this machine, outside: turns commands into flight, takes hits, spends Oxy. One
    /// instance per trip.
    /// </summary>
    public sealed class LocalFlyer : IFlyer, ICrewFlyer, IRescueFlyer
    {
        private readonly PlayerNumbers _numbers;
        private readonly PlayerSettings _settings;
        private readonly FlyerStats _stats;
        private readonly FlyerWorld _world;
        private readonly FlyerMotor _motor;
        private readonly FlyerFacing _facing;
        private readonly OxygenTank _tank;
        private readonly List<FlyerHit> _hits = new(8);

        private float _stepSeconds;
        private RecoilDef _recoil;
        private Vector2 _shotDirection;
        private int _dashCooldownSteps;
        private int _dashBufferSteps;
        private int _invulnerableSteps;
        private int _hitShieldSteps;
        private int _stunSteps;
        private int _controlLockSteps;
        private bool _isDepleted;
        private bool _isAboard;
        private float _rescueProtection;
        private bool _hasCrewSnapshot;
        private readonly bool _isCrewTrip;
        private readonly bool _isGuest;

        public LocalFlyer(PlayerId owner, FlyerStats stats, PlayerNumbers numbers, PlayerSettings settings, FlyerWorld world,
            bool isCrewTrip = false, bool isGuest = false)
        {
            Owner = owner;
            _isCrewTrip = isCrewTrip;
            _isGuest = isGuest;
            _stats = stats;
            _numbers = numbers;
            _settings = settings;
            _world = world;
            _motor = new FlyerMotor(numbers, settings);
            _facing = new FlyerFacing(settings);
            _tank = new OxygenTank(owner, stats.MaxOxygen, numbers);
        }

        public PlayerId Owner { get; }

        public Vector2 Position => _motor.Position;

        public Vector2 PreviousPosition => _motor.PreviousPosition;

        public Vector2 Velocity => _motor.Velocity;

        public Vector2 OwnVelocity => _motor.OwnVelocity;

        public bool IsBraking => _motor.IsBraking;

        public float Radius => _numbers.BodyRadius;

        public Vector2 Facing => _facing.Direction;

        public bool UsesHostOxygen => _isCrewTrip;

        public bool IsWaitingForCrew => _isGuest && !_hasCrewSnapshot;

        public bool IsOutside => !_isAboard && !_isDepleted;

        public bool IsSuffocating => SuffocationSeconds > 0f;

        public float SuffocationSeconds { get; private set; }

        public double TankOxygen { get => _tank.Exact; set => _tank.Exact = value; }

        public bool IsOxygenInfinite => _tank.IsInfinite;

        public void ApplyRescueTimers(float suffocationSeconds, float protectionSeconds)
        {
            if (suffocationSeconds > 0f && !IsSuffocating)
            {
                _motor.Stop();
                _hits.Clear();
                _stunSteps = _controlLockSteps = _dashBufferSteps = 0;
                _recoil = null;
                CancelHold();
                if (!_isGuest)
                {
                    _world.Pods.RequestRelease(Owner);
                }
            }

            SuffocationSeconds = suffocationSeconds;
            _rescueProtection = protectionSeconds;
        }

        public void ApplyCrewOxygen(in CrewOxygen snapshot)
        {
            if (IsWaitingForCrew && !string.IsNullOrEmpty(snapshot.SceneId) && snapshot.SceneId == _world.Map.Current?.Id)
            {
                _motor.Place(_world.Map.Current.Geometry, snapshot.Position);
            }
            _hasCrewSnapshot = true;
            if (!string.IsNullOrEmpty(snapshot.SceneId))
            {
                _tank.ApplySnapshot(snapshot.Oxygen, snapshot.BottleRestoreLeft);
            }
            ApplyRescueTimers(snapshot.SuffocationSeconds, snapshot.ProtectionSeconds);
        }

        public FlyerState State => _stunSteps > 0 || _controlLockSteps > 0 ? FlyerState.Stunned
            : _motor.IsDashing ? FlyerState.Dashing
            : FlyerState.Flying;

        /// <summary>Losing control to a creature's hit is not a stun: a hold only breaks when the hit says so.</summary>
        public bool CanInteract => IsOutside && !IsWaitingForCrew && !IsSuffocating && _stunSteps == 0;

        public bool IsDashing => _motor.IsDashing;

        // The timer drops before this step's hits are applied, so the last protected step does not cover the next one.
        public bool IsInvulnerable => _isAboard || IsSuffocating || _rescueProtection > 0f || _invulnerableSteps > 1;

        public float Oxygen => _tank.Current;

        public float MaxOxygen => _tank.Capacity;

        public float OxygenWarningRatio => _numbers.HalfWarningRatio;

        public float BottleRestoreLeft => _tank.BottleRestoreLeft;

        public float OxygenDrain => !IsOutside || IsSuffocating || _tank.IsInfinite ? 0f : _numbers.OxygenPerSecond * DrainFactor;

        // The small slack lets a multiplier that lands exactly on a threshold count, despite float rounding.
        public int OxygenDrainMarks => DrainFactor + 1e-5f >= _numbers.TwoMarkMultiplier ? 2
            : DrainFactor + 1e-5f >= _numbers.OneMarkMultiplier ? 1 : 0;

        private float DrainFactor => DistanceMultiplier() * _numbers.EnvironmentMultiplier
            * (IsTowing ? _numbers.TowOxygenMultiplier : 1f);

        public float DashCooldownRemaining => _dashCooldownSteps * _stepSeconds;

        public float DashCooldown => _stats.DashCooldown;

        public string TowedPodId => _world.Pods.TowedBy(Owner)?.Id;

        private bool IsTowing => _world.Pods.TowedBy(Owner) != null;

        private float MaxSpeed => _stats.MaxSpeed * (IsSuffocating ? _settings.SuffocationSpeed : TowSpeed);

        private float TowSpeed => _world.Pods.TowedBy(Owner)?.Towers.Count switch
        {
            2 => _settings.SharedTowSpeed,
            1 => _numbers.TowSpeedMultiplier,
            _ => 1f
        };

        public bool TakeHit(in FlyerHit hit)
        {
            if (_isDepleted || IsInvulnerable || (_isCrewTrip && _tank.IsEmpty))
            {
                return false;
            }
            _hits.Add(hit);
            return true;
        }

        public float RestoreOxygen(float amount)
        {
            return !IsOutside || IsSuffocating || _isGuest ? 0f : _tank.RestoreFromBottle(amount);
        }

        /// <summary>Oxy from a cache; no cap per trip.</summary>
        public void RestoreFromCache(float amount)
        {
            if (!_isDepleted && !_isGuest && !IsSuffocating && (!_isCrewTrip || !_isAboard))
            {
                _tank.Restore(amount);
            }
        }

        public void Teleport(Vector2 position)
        {
            CancelHold();
            _world.Pods.RequestRelease(Owner);
            _stunSteps = 0;
            _controlLockSteps = 0;
            _motor.Place(_world.Map.Current.Geometry, position);
        }

        public void ToggleInfiniteOxygen()
        {
            _tank.IsInfinite = !_tank.IsInfinite;
        }

        /// <summary>Arrives in a space at rest. Oxy, stun and cooldowns carry over.</summary>
        public void Enter(IMapGeometry geometry, Vector2 position, float facingDegrees)
        {
            CancelHold();
            // A hit from the step of the crossing still costs Oxy but must not throw the player around in the new space.
            for (var i = 0; i < _hits.Count; i++)
            {
                var hit = _hits[i];
                hit.PushVelocity = Vector2.zero;
                _hits[i] = hit;
            }
            _recoil = null;
            _dashBufferSteps = 0;
            _motor.Place(geometry, position);
            _facing.Reset(facingDegrees);
        }

        /// <summary>A shot pushes the shooter back in the next step.</summary>
        public void Recoil(RecoilDef recoil, Vector2 shotDirection)
        {
            if (IsOutside && !IsSuffocating)
            {
                _recoil = recoil;
            }
            _shotDirection = shotDirection;
        }

        public void Board()
        {
            if (_isAboard || _isDepleted)
            {
                return;
            }

            _isAboard = true;
            _hits.Clear();
            _motor.Hold();
            _motor.Stop();
            CancelHold();
            _world.Pods.RequestRelease(Owner);
        }

        public void Step(float deltaTime)
        {
            _stepSeconds = deltaTime;
            if (_isDepleted || _isAboard || IsWaitingForCrew)
            {
                _motor.Hold();
                return;
            }
            // Running out counts one step later, so a recall or refill finishing in the same step still saves the player.
            if (_tank.IsEmpty && !IsSuffocating)
            {
                if (!_isCrewTrip)
                {
                    Deplete();
                }
                return;
            }

            CountDown(ref _dashCooldownSteps);
            CountDown(ref _invulnerableSteps);
            CountDown(ref _hitShieldSteps);
            var hasControl = _stunSteps == 0 && _controlLockSteps == 0;
            CountDown(ref _stunSteps);
            CountDown(ref _controlLockSteps);

            var maxSpeed = MaxSpeed;
            if (IsTowing)
            {
                _motor.CutDash(maxSpeed);
            }

            var command = _world.Commands.Current;
            var steer = hasControl ? Vector2.ClampMagnitude(command.Move, 1f) : Vector2.zero;
            var aim = command.IsAiming ? command.AimOffsetFrom(Position) : Vector2.zero;
            _facing.Step(!IsSuffocating && (command.FirePressed || command.FireHeld), aim, steer, deltaTime);
            ApplyRecoil(steer != Vector2.zero);
            if (command.IsInputReset)
            {
                _dashBufferSteps = 0;
            }
            var oxygenCost = IsSuffocating ? 0f : TryDash(command.DashPressed, hasControl, steer, deltaTime);

            // Once per step and before RimInputFactor: the map tracks the current from these calls.
            var rim = _world.Map.RimPush(Position);
            _motor.Step(
                new FlightControl
                {
                    Steer = steer * _world.Map.RimInputFactor,
                    IsLocked = !hasControl,
                    MaxSpeed = maxSpeed,
                    Flow = _world.Hazards.FlowAt(Position, Radius),
                    Rim = rim
                },
                deltaTime);

            oxygenCost += ApplyHits(deltaTime);
            if (!_isGuest && !IsSuffocating)
            {
                _tank.Drain((TripCut.HoldsPlayer ? 0d : (double)OxygenDrain * deltaTime) + oxygenCost);
            }
        }

        // Straight line from the airlock, linear between the table's points, flat outside them. The suit cuts the extra.
        private float DistanceMultiplier()
        {
            return DistanceMultiplier(Position, _world.Map.Current?.AirlockPoint, _numbers.OxygenByDistance,
                _stats.DistanceOxyReduction);
        }

        internal static float DistanceMultiplier(Vector2 position, Vector2? airlock, Vector2[] points, float reduction)
        {
            if (airlock == null || points.Length == 0)
            {
                return 1f;
            }
            var distance = Vector2.Distance(position, airlock.Value);
            var next = 0;
            while (next < points.Length && points[next].x < distance)
            {
                next++;
            }
            var multiplier = next == 0 ? points[0].y
                : next == points.Length ? points[next - 1].y
                : Mathf.Lerp(points[next - 1].y, points[next].y,
                    Mathf.InverseLerp(points[next - 1].x, points[next].x, distance));
            return 1f + (multiplier - 1f) * (1f - reduction);
        }

        private static void CountDown(ref int steps)
        {
            if (steps > 0)
            {
                steps--;
            }
        }

        // Pushed back by a shot, unless that would end up close to a hazard and closer than now.
        private void ApplyRecoil(bool isSteering)
        {
            var recoil = _recoil;
            _recoil = null;
            if (recoil == null || _motor.IsDashing)
            {
                return;
            }
            var velocity = _shotDirection * (-recoil.PushSpeed * (isSteering ? recoil.MovingFactor : 1f));
            var landing = Position + velocity * (velocity.magnitude / (2f * _numbers.Deceleration));
            var hazards = _world.Hazards.Active;
            for (var i = 0; i < hazards.Count; i++)
            {
                var gap = hazards[i].DistanceTo(landing) - Radius;
                if (gap < recoil.HazardMargin && gap < hazards[i].DistanceTo(Position) - Radius)
                {
                    return;
                }
            }
            _motor.Kick(velocity);
        }

        /// <summary>Returns the Oxy the dash costs, 0 when there was none.</summary>
        private float TryDash(bool isPressed, bool hasControl, Vector2 steer, float deltaTime)
        {
            if (isPressed)
            {
                _dashBufferSteps = 1 + StepCount.Of(_settings.DashBufferSeconds, deltaTime);
            }
            if (_dashBufferSteps == 0)
            {
                return 0f;
            }
            _dashBufferSteps--;
            var isReady = hasControl && !IsTowing && !_motor.IsDashing && _dashCooldownSteps == 0;
            if (isPressed && isReady && _tank.Current <= _numbers.DashOxygenCost)
            {
                EventBus<PlayerDashDeniedEvent>.Publish(new PlayerDashDeniedEvent(Owner));
            }
            if (!isReady || _tank.Current <= _numbers.DashOxygenCost)
            {
                return 0f;
            }

            _dashBufferSteps = 0;
            var direction = steer == Vector2.zero ? Facing : steer.normalized;
            _motor.StartDash(direction, deltaTime);
            _dashCooldownSteps = StepCount.Of(_stats.DashCooldown, deltaTime);
            _invulnerableSteps = StepCount.Of(_numbers.DashInvulnerableSeconds, deltaTime);
            BreakHold(InteractionInterrupts.Dash);
            EventBus<PlayerDashedEvent>.Publish(new PlayerDashedEvent(Owner, direction));
            return _numbers.DashOxygenCost;
        }

        /// <summary>Applies this step's hits and returns the Oxy they cost.</summary>
        private float ApplyHits(float deltaTime)
        {
            var oxygenLost = 0f;
            // A dash started in this very step still dodges them.
            for (var i = 0; i < _hits.Count && _invulnerableSteps == 0; i++)
            {
                oxygenLost += ApplyHit(_hits[i], deltaTime);
            }
            _hits.Clear();
            return oxygenLost;
        }

        private float ApplyHit(FlyerHit hit, float deltaTime)
        {
            if (!hit.IsHazard && _hitShieldSteps > 0)
            {
                // Right after a creature's hit the next ones only shove.
                hit = new FlyerHit { SourceId = hit.SourceId, PushVelocity = hit.PushVelocity, PushSeconds = hit.PushSeconds };
            }
            hit.OxygenDamage *= _stats.DamageMultiplier;
            if (hit.PushVelocity != Vector2.zero)
            {
                _motor.Push(hit.PushVelocity, hit.PushSeconds);
            }
            if (hit.IsHazard)
            {
                BreakHold(InteractionInterrupts.AnyHit | InteractionInterrupts.HeavyHit);
                _stunSteps = Mathf.Max(_stunSteps, StepCount.Of(hit.StunSeconds, deltaTime));
            }
            else if (hit.OxygenDamage > 0f || hit.StunSeconds > 0f)
            {
                BreakHold(hit.InterruptsInteraction
                    ? InteractionInterrupts.AnyHit | InteractionInterrupts.HeavyHit
                    : InteractionInterrupts.AnyHit);
                _controlLockSteps = Mathf.Max(_controlLockSteps, StepCount.Of(hit.StunSeconds, deltaTime));
                _hitShieldSteps = StepCount.Of(hit.InvulnerableSeconds, deltaTime);
            }
            if (hit.StunSeconds > 0f)
            {
                _motor.CutDash(MaxSpeed);
            }
            EventBus<PlayerHitEvent>.Publish(new PlayerHitEvent(Owner, hit));
            return hit.OxygenDamage;
        }

        private void Deplete()
        {
            _isDepleted = true;
            _hits.Clear();
            _motor.Hold();
            _motor.Stop();
            CancelHold();
            _world.Pods.RequestRelease(Owner);
            // Last: the trip may end, and this flyer with it, inside the event.
            EventBus<OxygenDepletedEvent>.Publish(new OxygenDepletedEvent(Owner));
        }

        private void BreakHold(InteractionInterrupts cause)
        {
            if (ReferenceEquals(_world.Interactions.Actor, this))
            {
                _world.Interactions.Interrupt(cause);
            }
        }

        private void CancelHold()
        {
            if (ReferenceEquals(_world.Interactions.Actor, this))
            {
                _world.Interactions.Cancel();
            }
        }
    }
}
