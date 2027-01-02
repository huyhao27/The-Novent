using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// How one animal swims: speeding up and slowing down, how much its state slows it, and its way around
    /// what blocks it.
    /// </summary>
    public sealed class CreatureMotor
    {
        private readonly CreatureBody _body;
        private readonly CreatureMovementDef _movement;
        private readonly CreaturesSettings _settings;
        private readonly CreaturePath _path = new();
        private readonly StuckWatch _stuck;
        private float _previousSlow = 1f;
        private float _lookSeconds;
        private float _turn;
        private float _avoidSide;
        private bool _isWayBlocked;

        public CreatureMotor(CreatureBody body, CreatureMovementDef movement, CreaturesSettings settings, bool startsLeft)
        {
            _body = body;
            _movement = movement;
            _settings = settings;
            _stuck = new StuckWatch(movement.StuckRepathSeconds, settings.Navigation.BlockedShare);
            Side = startsLeft ? -1f : 1f;
        }

        /// <summary>Speed factor of this step from hits, wounds and the beam; 1 = unhurt. Dashes ignore it.</summary>
        public float Slow { get; private set; } = 1f;

        /// <summary>Which way it circles its prey: 1 or -1.</summary>
        public float Side { get; private set; }

        /// <summary>How long it has been getting nowhere; 0 while it moves on.</summary>
        public float StuckSeconds => _stuck.Seconds;

        /// <summary>It has been stuck long enough for its species to drop what it is after.</summary>
        public bool IsGivingUp => _stuck.Seconds > 0f && StepTimer.HasReached(_stuck.Seconds, _movement.StuckGiveUpSeconds);

        public void SetSlow(float factor)
        {
            _previousSlow = Slow;
            Slow = factor;
        }

        /// <summary>It is up to something else now: the old way does not matter any more.</summary>
        public void Restart()
        {
            _stuck.Restart();
            _path.Clear();
            _lookSeconds = 0f;
        }

        /// <summary>It picked another place to go: give that one its full time.</summary>
        public void ForgiveStuck()
        {
            _stuck.Forgive();
        }

        /// <summary>Swims to a point, around whatever is in between.</summary>
        public void MoveTo(Vector2 point, float topSpeed, CreatureNavigation navigation, float deltaTime)
        {
            var goal = navigation.OutsideAirlock(point, _body);
            if (goal != point && Vector2.Distance(goal, _body.Position) < navigation.Settings.PointArrival
                && !navigation.IsInsideAirlock(_body.Position, _body.Radius))
            {
                _body.Stop();
                _stuck.Forgive();
                return;
            }
            point = goal;
            if (IsTimeToLook(navigation, deltaTime))
            {
                _path.Update(navigation, _body.Position, point, _body.Radius, _isWayBlocked);
                _isWayBlocked = false;
            }
            var next = _path.Next(_body.Position, point, navigation.Settings.PointArrival);
            Advance(next - _body.Position, topSpeed, navigation, deltaTime);
        }

        /// <summary>Swims in a direction, turning aside from what is right ahead.</summary>
        public void Move(Vector2 direction, float topSpeed, CreatureNavigation navigation, float deltaTime)
        {
            if (direction != Vector2.zero && IsTimeToLook(navigation, deltaTime))
            {
                var distance = _body.Radius + navigation.Settings.LookAhead;
                _turn = navigation.Water.TurnToClear(_body.Position, direction.normalized, distance, _body.Radius, _avoidSide);
                _avoidSide = _turn == 0f ? 0f : Mathf.Sign(_turn);
            }
            Advance(_turn == 0f ? direction : OpenWater.Rotate(direction, _turn), topSpeed, navigation, deltaTime);
        }

        /// <summary>Slides around a point it is facing, waiting for its next attack; turns round where it cannot go on.</summary>
        public void Circle(Vector2 centre, IMapGeometry geometry, float deltaTime)
        {
            var from = _body.Position;
            var towards = (centre - from).normalized;
            _body.TurnTowards(towards, deltaTime);
            var wanted = Slow * _settings.CirclingSpeed * deltaTime;
            _body.Slide(geometry, new Vector2(-towards.y, towards.x) * (Side * wanted), deltaTime);
            if (Vector2.Distance(from, _body.Position) < wanted * _settings.Navigation.BlockedShare)
            {
                Side = -Side;
            }
        }

        private bool IsTimeToLook(CreatureNavigation navigation, float deltaTime)
        {
            _lookSeconds = StepTimer.CountDown(_lookSeconds, deltaTime);
            if (_lookSeconds > 0f)
            {
                return false;
            }
            _lookSeconds = navigation.Settings.LookSeconds;
            return true;
        }

        private void Advance(Vector2 direction, float topSpeed, CreatureNavigation navigation, float deltaTime)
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
            var from = _body.Position;
            _body.Slide(navigation.Geometry, direction * (speed * deltaTime), deltaTime);
            if (_stuck.Add(from, _body.Position, speed * deltaTime, deltaTime))
            {
                TryAnotherWay();
            }
            _body.TurnTowards(direction, deltaTime);
        }

        private void TryAnotherWay()
        {
            _isWayBlocked = true;
            _avoidSide = -(_avoidSide != 0f ? _avoidSide : Side);
            _lookSeconds = 0f;
        }

        private float Accelerate(float speed, float topSpeed, float deltaTime)
        {
            var rate = topSpeed > speed ? _movement.Acceleration : _movement.Deceleration;
            return rate <= 0f ? topSpeed : Mathf.MoveTowards(speed, topSpeed, rate * deltaTime);
        }
    }
}
