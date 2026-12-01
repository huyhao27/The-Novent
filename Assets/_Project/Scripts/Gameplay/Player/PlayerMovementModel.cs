using System;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// Flight rules for one player on the space plane (x = world X, y = world Z), engine-free so it
    /// runs in EditMode tests. Per-player state owned by the player's own machine (owner-authoritative
    /// per project-overview): no host request is needed to move, only to change shared state.
    /// </summary>
    public sealed class PlayerMovementModel
    {
        private const float EighthTurn = Mathf.PI / 4f;

        private readonly PlayerMovementConfig _config;
        private float _thrustTime;
        private float _timeSinceImpact = float.PositiveInfinity;

        public PlayerMovementModel(PlayerMovementConfig config, PlayerId owner)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            _config = config;
            Owner = owner;
        }

        public PlayerId Owner { get; private set; }
        public Vector2 Velocity { get; private set; }
        public float Speed => Velocity.magnitude;
        public PlayerMovementState State { get; private set; } = PlayerMovementState.Idle;

        /// <summary>+1 facing right, -1 facing left. GDD: without aiming, face the horizontal flight direction.</summary>
        public int FacingSign { get; private set; } = 1;

        /// <summary>Called by the network adapter when ownership of this player is assigned.</summary>
        public void AssignOwner(PlayerId owner)
        {
            Owner = owner;
        }

        /// <summary>
        /// Overwrites the velocity with what physics produced (e.g. after sliding along a wall),
        /// so the next step continues from where the body really is.
        /// </summary>
        public void SetVelocity(Vector2 velocity)
        {
            Velocity = velocity;
        }

        /// <summary>Advances flight by one step. Brake overrides thrust while held.</summary>
        public void Step(Vector2 moveInput, bool isBrakeHeld, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _timeSinceImpact += deltaTime;
            var direction = ResolveDirection(moveInput);
            var isThrusting = !isBrakeHeld && direction != Vector2.zero;

            if (isThrusting && State != PlayerMovementState.Thrusting)
            {
                StartThrust(direction);
            }

            Vector2 target;
            float rate;
            if (isBrakeHeld)
            {
                target = Vector2.zero;
                rate = _config.BrakeDeceleration;
            }
            else if (isThrusting)
            {
                target = direction * _config.MaxSpeed;
                rate = _config.Acceleration * SpoolUpScale();
                if (Vector2.Dot(Velocity, direction) < 0f)
                {
                    rate *= _config.ReverseAccelerationMultiplier;
                }
                _thrustTime += deltaTime;
            }
            else
            {
                // Exponential drag first: a long slide that fades out, then constant friction to finish at 0.
                Velocity *= Mathf.Exp(-_config.DriftDrag * deltaTime);
                target = Vector2.zero;
                rate = _config.Friction;
            }

            // Steering toward a target velocity (not adding force) keeps diagonals at exactly MaxSpeed
            // and lets direction changes carry the old drift for a moment — the inertia the GDD asks for.
            Velocity = Vector2.MoveTowards(Velocity, target, rate * deltaTime);

            if (isThrusting && Mathf.Abs(direction.x) > 0.01f)
            {
                FacingSign = direction.x > 0f ? 1 : -1;
            }

            UpdateState(isThrusting, isBrakeHeld);
        }

        /// <summary>
        /// Called when the body touches a surface. Removes the into-surface part of the velocity (bouncing
        /// back part of it on a crash) and, if fast enough and off cooldown, publishes PlayerImpactEvent.
        /// </summary>
        /// <param name="surfaceNormal">Normal on the flight plane pointing from the surface toward the player.</param>
        /// <param name="point">World contact point, passed through to the event.</param>
        /// <returns>True if this touch counted as a crash.</returns>
        public bool RegisterImpact(Vector2 surfaceNormal, Vector3 point)
        {
            if (surfaceNormal == Vector2.zero)
            {
                return false;
            }
            var normal = surfaceNormal.normalized;
            var intoSpeed = -Vector2.Dot(Velocity, normal);
            if (intoSpeed <= 0f)
            {
                return false;
            }

            var isCrash = intoSpeed >= _config.ImpactMinSpeed && _timeSinceImpact >= _config.ImpactCooldown;
            var bounce = isCrash ? _config.ImpactBounce : 0f;
            Velocity += (1f + bounce) * intoSpeed * normal;

            if (!isCrash)
            {
                return false;
            }
            _timeSinceImpact = 0f;
            EventBus<PlayerImpactEvent>.Publish(new PlayerImpactEvent(Owner, point, normal, intoSpeed));
            return true;
        }

        /// <summary>Distance covered while slowing from <paramref name="speed"/> to 0 at a constant rate.</summary>
        public static float StoppingDistance(float speed, float deceleration)
        {
            if (deceleration <= 0f)
            {
                return float.PositiveInfinity;
            }
            return speed * speed / (2f * deceleration);
        }

        /// <summary>Nearest of the 8 compass directions as a unit vector; zero for zero input.</summary>
        public static Vector2 SnapToEightDirections(Vector2 input)
        {
            if (input == Vector2.zero)
            {
                return Vector2.zero;
            }
            var angle = Mathf.Round(Mathf.Atan2(input.y, input.x) / EighthTurn) * EighthTurn;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        /// <summary>
        /// Distance slid with no input from <paramref name="speed"/> until stopped, for the current config
        /// (drag + friction have no simple closed form together, so it is stepped).
        /// </summary>
        public static float EstimateCoastDistance(PlayerMovementConfig config, float speed, float deltaTime = 0.02f)
        {
            if (config.Friction <= 0f && config.DriftDrag <= 0f)
            {
                return float.PositiveInfinity;
            }
            var distance = 0f;
            for (var i = 0; i < 10000 && speed > 0f; i++)
            {
                speed = Mathf.Max(0f, speed * Mathf.Exp(-config.DriftDrag * deltaTime) - config.Friction * deltaTime);
                distance += speed * deltaTime;
            }
            return distance;
        }

        private void StartThrust(Vector2 direction)
        {
            // Thrust that resumes while already drifting fast starts with the engine partly spooled.
            var speedShare = _config.MaxSpeed > 0f ? Mathf.Clamp01(Speed / _config.MaxSpeed) : 1f;
            _thrustTime = _config.AccelerationRampTime * speedShare;

            if (Speed > _config.LaunchMaxSpeed)
            {
                return;
            }
            Velocity += direction * _config.LaunchImpulse;
            EventBus<PlayerLaunchedEvent>.Publish(new PlayerLaunchedEvent(Owner, direction));
        }

        private float SpoolUpScale()
        {
            if (_config.AccelerationRampTime <= 0f)
            {
                return 1f;
            }
            var progress = Mathf.Clamp01(_thrustTime / _config.AccelerationRampTime);
            return Mathf.Lerp(_config.LaunchAccelerationScale, 1f, progress * progress * (3f - 2f * progress));
        }

        private Vector2 ResolveDirection(Vector2 moveInput)
        {
            if (moveInput.sqrMagnitude < _config.InputDeadZone * _config.InputDeadZone)
            {
                return Vector2.zero;
            }
            return _config.SnapToEightDirections
                ? SnapToEightDirections(moveInput)
                : Vector2.ClampMagnitude(moveInput, 1f);
        }

        private void UpdateState(bool isThrusting, bool isBrakeHeld)
        {
            var isMoving = Velocity != Vector2.zero;
            PlayerMovementState next;
            if (isThrusting)
            {
                next = PlayerMovementState.Thrusting;
            }
            else if (isBrakeHeld && isMoving)
            {
                next = PlayerMovementState.Braking;
            }
            else if (isMoving)
            {
                next = PlayerMovementState.Drifting;
            }
            else
            {
                next = PlayerMovementState.Idle;
            }

            if (next == State)
            {
                return;
            }
            var previous = State;
            State = next;
            EventBus<PlayerMovementStateChangedEvent>.Publish(new PlayerMovementStateChangedEvent(Owner, previous, next));
        }
    }
}
