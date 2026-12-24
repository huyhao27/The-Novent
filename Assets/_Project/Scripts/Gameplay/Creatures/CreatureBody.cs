using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Where a creature or boss part is, how it moves and which way it looks.</summary>
    public sealed class CreatureBody
    {
        private float _facingDegrees;

        public CreatureBody(Vector2 position, float radius, float turnSpeed, float facingDegrees)
        {
            Position = position;
            PreviousPosition = position;
            Radius = radius;
            TurnSpeed = turnSpeed;
            FacingDegrees = facingDegrees;
        }

        public Vector2 Position { get; set; }

        public Vector2 PreviousPosition { get; private set; }

        public Vector2 Velocity { get; private set; }

        public float Radius { get; set; }

        /// <summary>Degrees per second; 0 = turns at once.</summary>
        public float TurnSpeed { get; set; }

        /// <summary>0 = +x, 90 = +z.</summary>
        public float FacingDegrees
        {
            get => _facingDegrees;
            set
            {
                _facingDegrees = value;
                var radians = value * Mathf.Deg2Rad;
                Facing = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
            }
        }

        public Vector2 Facing { get; private set; }

        public void BeginStep()
        {
            PreviousPosition = Position;
        }

        public void Stop()
        {
            Velocity = Vector2.zero;
        }

        /// <summary>Moves with collision; Velocity becomes what was really covered.</summary>
        public void Slide(IMapGeometry geometry, Vector2 displacement, float deltaTime)
        {
            var end = geometry.Slide(Position, displacement, Radius);
            Velocity = (end - Position) / deltaTime;
            Position = end;
        }

        public void TurnTowards(Vector2 direction, float deltaTime)
        {
            if (direction == Vector2.zero)
            {
                return;
            }
            var wanted = AngleOf(direction);
            if (TurnSpeed <= 0f)
            {
                FacingDegrees = wanted;
                return;
            }
            var limit = TurnSpeed * deltaTime;
            var turn = Mathf.Clamp(DeltaAngle(FacingDegrees, wanted), -limit, limit);
            FacingDegrees = DeltaAngle(0f, FacingDegrees + turn);
        }

        /// <summary>Keeps the whole body inside a room.</summary>
        public void ClampInside(Rect area)
        {
            Position = new Vector2(
                Mathf.Max(area.xMin + Radius, Mathf.Min(area.xMax - Radius, Position.x)),
                Mathf.Max(area.yMin + Radius, Mathf.Min(area.yMax - Radius, Position.y)));
        }

        public static float AngleOf(Vector2 direction)
        {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        /// <summary>Signed way from one angle to another, −180 to 180.</summary>
        public static float DeltaAngle(float from, float to)
        {
            return Mathf.DeltaAngle(from, to);
        }
    }
}
