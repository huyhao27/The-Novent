using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// How one animal swims: speeding up and slowing down, how much its state slows it, and slipping
    /// around what blocks it.
    /// </summary>
    public sealed class CreatureMotor
    {
        private readonly CreatureBody _body;
        private readonly CreatureMovementDef _movement;
        private readonly CreaturesSettings _settings;
        private float _previousSlow = 1f;
        private float _detourSeconds;

        public CreatureMotor(CreatureBody body, CreatureMovementDef movement, CreaturesSettings settings, bool startsLeft)
        {
            _body = body;
            _movement = movement;
            _settings = settings;
            Side = startsLeft ? -1f : 1f;
        }

        /// <summary>Speed factor of this step from hits, wounds and the beam; 1 = unhurt. Dashes ignore it.</summary>
        public float Slow { get; private set; } = 1f;

        /// <summary>Which way it slips around obstacles and circles its prey: 1 or -1.</summary>
        public float Side { get; private set; }

        public void SetSlow(float factor)
        {
            _previousSlow = Slow;
            Slow = factor;
        }

        public void MoveTo(Vector2 point, float topSpeed, IMapGeometry geometry, float deltaTime)
        {
            Move(point - _body.Position, topSpeed, geometry, deltaTime);
        }

        public void Move(Vector2 direction, float topSpeed, IMapGeometry geometry, float deltaTime)
        {
            var length = direction.magnitude;
            if (length <= 0f || topSpeed <= 0f)
            {
                _body.Stop();
                return;
            }
            // The factor is applied last, on top of the acceleration, so a hit bites on the same step.
            var speed = Slow * Accelerate(_body.Velocity.magnitude / _previousSlow, topSpeed, deltaTime);
            direction /= length;
            if (_detourSeconds > 0f)
            {
                _detourSeconds -= deltaTime;
                direction = new Vector2(-direction.y, direction.x) * Side;
            }

            var from = _body.Position;
            var wanted = speed * deltaTime;
            _body.Slide(geometry, direction * wanted, deltaTime);
            if (_detourSeconds <= 0f && Vector2.Distance(from, _body.Position) < wanted * _settings.BlockedShare)
            {
                _detourSeconds = _settings.DetourSeconds;
                Side = -Side;
            }
            _body.TurnTowards(direction, deltaTime);
        }

        /// <summary>Slides around a point it is facing, waiting for its next attack.</summary>
        public void Circle(Vector2 centre, IMapGeometry geometry, float deltaTime)
        {
            var towards = (centre - _body.Position).normalized;
            _body.TurnTowards(towards, deltaTime);
            var sideways = new Vector2(-towards.y, towards.x) * (Side * Slow * _settings.CirclingSpeed * deltaTime);
            _body.Slide(geometry, sideways, deltaTime);
        }

        private float Accelerate(float speed, float topSpeed, float deltaTime)
        {
            var rate = topSpeed > speed ? _movement.Acceleration : _movement.Deceleration;
            return rate <= 0f ? topSpeed : Mathf.MoveTowards(speed, topSpeed, rate * deltaTime);
        }
    }
}
