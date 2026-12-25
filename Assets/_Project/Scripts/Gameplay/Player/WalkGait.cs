using System;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>Speed on foot: from a walk into a jog, and the short run-up and stop around both.</summary>
    public sealed class WalkGait
    {
        private readonly PlayerNumbers _numbers;
        private Vector2 _heading;
        private float _heldSeconds;

        public WalkGait(PlayerNumbers numbers)
        {
            _numbers = numbers ?? throw new ArgumentNullException(nameof(numbers));
        }

        /// <summary>Where the legs want to go; walls may allow less.</summary>
        public Vector2 Drive { get; private set; }

        public void Stop()
        {
            Drive = Vector2.zero;
            _heading = Vector2.zero;
            _heldSeconds = 0f;
        }

        /// <param name="steer">Length 0-1.</param>
        /// <param name="fixedSpeed">Speed without a walk before it; 0 = walk, then jog.</param>
        public void Step(Vector2 steer, float fixedSpeed, float deltaTime)
        {
            var isMoving = steer != Vector2.zero;
            if (isMoving)
            {
                var direction = steer.normalized;
                // Turning back starts from a walk again.
                _heldSeconds = Vector2.Dot(_heading, direction) > 0f ? _heldSeconds + deltaTime : 0f;
                _heading = direction;
            }
            else
            {
                _heading = Vector2.zero;
                _heldSeconds = 0f;
            }
            var speed = fixedSpeed > 0f ? fixedSpeed : StationSpeed();
            var change = isMoving ? _numbers.WalkAcceleration : _numbers.WalkDeceleration;
            Drive = Vector2.MoveTowards(Drive, steer * speed, change * deltaTime);
        }

        private float StationSpeed()
        {
            var blend = Mathf.Clamp01((_heldSeconds - _numbers.JogDelaySeconds) / Mathf.Max(1e-4f, _numbers.JogBlendSeconds));
            return Mathf.SmoothStep(_numbers.WalkSpeed, _numbers.JogSpeed, blend);
        }
    }
}
