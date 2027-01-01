using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>Smooths a position that arrives now and then: runs on with the last velocity and eases onto the truth.</summary>
    public sealed class RemoteTrack
    {
        public const float MaxLeadSeconds = 0.25f;
        public const float SnapDistance = 6f;
        private const float Ease = 0.2f;

        private Vector2 _target;
        private Vector2 _velocity;
        private float _age;
        private bool _hasValue;

        public Vector2 Position { get; private set; }

        public Vector2 PreviousPosition { get; private set; }

        public void Hear(Vector2 position, Vector2 velocity)
        {
            _target = position;
            _velocity = velocity;
            _age = 0f;
            if (!_hasValue || (position - Position).sqrMagnitude > SnapDistance * SnapDistance)
            {
                _hasValue = true;
                Position = position;
                PreviousPosition = position;
            }
        }

        public void Step(float deltaTime)
        {
            PreviousPosition = Position;
            // Silence stops them rather than letting them fly off.
            var isLeading = _age < MaxLeadSeconds;
            _age += deltaTime;
            var expected = _target + _velocity * Mathf.Min(_age, MaxLeadSeconds);
            var next = isLeading ? Position + _velocity * deltaTime : Position;
            Position = Vector2.Lerp(next, expected, Ease);
        }
    }
}
