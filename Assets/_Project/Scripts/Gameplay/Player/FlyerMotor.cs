using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// Moves the flyer: own thrust or dash, plus what pushes it (vents, knockback, the rim), then
    /// collision. Each part keeps its own velocity so an outside push never eats into the player's
    /// steering and fades on its own.
    /// </summary>
    public sealed class FlyerMotor
    {
        // u/s: letting go slower than this stops without showing the brake (GD-172).
        private const float BrakeShowSpeed = 1.5f;

        private readonly PlayerNumbers _numbers;
        private readonly PlayerSettings _settings;

        private IMapGeometry _geometry;
        private Vector2 _own;
        private Vector2 _dash;
        private Vector2 _flow;
        private Vector2 _push;
        private Vector2 _rim;
        private int _dashSteps;
        private int _pushSteps;
        private float _pushSeconds;
        private int _stuckSteps;
        private bool _wasSteering;
        private bool _isReleased;
        private bool _showsBrake;

        public FlyerMotor(PlayerNumbers numbers, PlayerSettings settings)
        {
            _numbers = numbers;
            _settings = settings;
        }

        public Vector2 Position { get; private set; }

        public Vector2 PreviousPosition { get; private set; }

        /// <summary>What the thrusters do, without anything that pushes from outside.</summary>
        public Vector2 OwnVelocity => IsDashing ? _dash : _own;

        public Vector2 Velocity => OwnVelocity + Capped(_flow, _push) + _rim;

        public bool IsDashing => _dashSteps > 0;

        /// <summary>Coasting to a stop from a speed worth showing.</summary>
        public bool IsBraking => _showsBrake && !IsDashing && !IsPushedFromOutside;

        private bool IsPushedFromOutside => _flow != Vector2.zero || _push != Vector2.zero || _rim != Vector2.zero;

        /// <summary>Puts the flyer somewhere at rest.</summary>
        public void Place(IMapGeometry geometry, Vector2 position)
        {
            _geometry = geometry;
            Position = position;
            PreviousPosition = position;
            _stuckSteps = 0;
            Stop();
        }

        public void Stop()
        {
            _own = _dash = _flow = _push = _rim = Vector2.zero;
            _dashSteps = 0;
            _pushSteps = 0;
            _pushSeconds = 0f;
            _wasSteering = _isReleased = _showsBrake = false;
        }

        /// <summary>Marks the start of a step in which nothing may move the flyer.</summary>
        public void Hold()
        {
            PreviousPosition = Position;
        }

        /// <summary>Adds to the flyer's own velocity; the usual friction takes it back.</summary>
        public void Kick(Vector2 velocity)
        {
            _own += velocity;
        }

        public void StartDash(Vector2 direction, float deltaTime)
        {
            _dash = direction * _numbers.DashSpeed;
            _dashSteps = Mathf.Max(1, StepCount.Of(_numbers.DashSeconds, deltaTime));
        }

        /// <summary>Ends a dash early, leaving normal speed in its direction.</summary>
        public void CutDash(float maxSpeed)
        {
            if (!IsDashing)
            {
                return;
            }
            _dashSteps = 0;
            _own = Vector2.ClampMagnitude(_dash, maxSpeed);
        }

        /// <summary>Knockback: full speed for the given time, then friction. Replaces the previous one.</summary>
        public void Push(Vector2 velocity, float seconds)
        {
            _push = velocity;
            _pushSeconds = seconds;
            _pushSteps = 0;
        }

        public void Step(in FlightControl control, float deltaTime)
        {
            PreviousPosition = Position;
            if (_pushSeconds > 0f)
            {
                _pushSteps = StepCount.Of(_pushSeconds, deltaTime);
                _pushSeconds = 0f;
            }

            var move = StepOwn(control, deltaTime);
            move += Capped(StepFlow(control.Flow, deltaTime), StepPush(deltaTime));
            _rim = control.Rim;
            move += _rim;

            var sweep = _geometry.Sweep(Position, move * deltaTime, _numbers.BodyRadius, _numbers.CornerCorrection);
            Position = sweep.Position;
            if (sweep.HasHit)
            {
                _own = sweep.ClipVelocity(_own);
                _dash = sweep.ClipVelocity(_dash);
                _flow = sweep.ClipVelocity(_flow);
                _push = sweep.ClipVelocity(_push);
                _rim = sweep.ClipVelocity(_rim);
            }

            if (_dashSteps > 0 && --_dashSteps == 0)
            {
                _own = Vector2.ClampMagnitude(_dash, control.MaxSpeed);
            }
            EjectWhenStuck(deltaTime);
        }

        private Vector2 StepOwn(in FlightControl control, float deltaTime)
        {
            if (IsDashing)
            {
                return _dash;
            }
            var isSteering = control.Steer != Vector2.zero;
            if (isSteering || control.IsLocked)
            {
                _isReleased = _showsBrake = false;
            }
            else if (_wasSteering)
            {
                _isReleased = true;
                _showsBrake = _own.magnitude >= BrakeShowSpeed;
            }
            _wasSteering = isSteering;

            var step = _isReleased && !IsPushedFromOutside
                ? FlightMath.Approach(_own, Vector2.zero, _numbers.ReleaseDeceleration, deltaTime)
                : FlightMath.Steer(_own, control.Steer, control.MaxSpeed, _numbers, deltaTime);
            _own = step.End;
            if (_own == Vector2.zero)
            {
                _isReleased = _showsBrake = false;
            }
            return step.Average;
        }

        private Vector2 StepFlow(Vector2 flow, float deltaTime)
        {
            // A vent carries at once; only leaving it fades.
            if (flow != Vector2.zero)
            {
                _flow = flow;
                return flow;
            }
            return Fade(ref _flow, deltaTime);
        }

        private Vector2 StepPush(float deltaTime)
        {
            if (_pushSteps > 0)
            {
                _pushSteps--;
                return _push;
            }
            return Fade(ref _push, deltaTime);
        }

        private Vector2 Fade(ref Vector2 velocity, float deltaTime)
        {
            var step = FlightMath.Approach(velocity, Vector2.zero, _numbers.Deceleration, deltaTime);
            velocity = step.End;
            return step.Average;
        }

        private Vector2 Capped(Vector2 flow, Vector2 push)
        {
            return Vector2.ClampMagnitude(flow + push, _numbers.ExternalSpeedCap);
        }

        private void EjectWhenStuck(float deltaTime)
        {
            if (_geometry.IsFree(Position, _numbers.BodyRadius - _settings.StuckDepth))
            {
                _stuckSteps = 0;
                return;
            }
            if (++_stuckSteps <= StepCount.Of(_numbers.StuckEjectSeconds, deltaTime))
            {
                return;
            }
            Position = _geometry.NearestFree(Position, _numbers.BodyRadius);
            _own = Vector2.zero;
            _stuckSteps = 0;
        }
    }
}
