using System;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>Speed on foot: the selected station gait and the acceleration around it.</summary>
    public sealed class WalkGait
    {
        private readonly PlayerNumbers _numbers;
        private float _runBlend;

        public WalkGait(PlayerNumbers numbers)
        {
            _numbers = numbers ?? throw new ArgumentNullException(nameof(numbers));
        }

        /// <summary>Where the legs want to go; walls may allow less.</summary>
        public Vector2 Drive { get; private set; }

        public void Stop()
        {
            Drive = Vector2.zero;
            _runBlend = 0f;
        }

        public void Step(Vector2 steer, bool isRunHeld, float fixedSpeed, float deltaTime)
        {
            var target = fixedSpeed > 0f ? steer * fixedSpeed : StationDrive(steer, isRunHeld, deltaTime);
            var change = target.sqrMagnitude > 1e-12f ? _numbers.WalkAcceleration : _numbers.WalkDeceleration;
            Drive = Vector2.MoveTowards(Drive, target, change * deltaTime);
        }

        private Vector2 StationDrive(Vector2 steer, bool isRunHeld, float deltaTime)
        {
            _runBlend = Mathf.MoveTowards(_runBlend, isRunHeld ? 1f : 0f,
                deltaTime / _numbers.JogBlendSeconds);
            var stick = steer.magnitude;
            if (stick <= 1e-6f)
            {
                return Vector2.zero;
            }

            var speed = Mathf.SmoothStep(_numbers.WalkSpeed, _numbers.JogSpeed, _runBlend);
            return steer / stick * (speed * Mathf.Lerp(stick, 1f, _runBlend));
        }
    }
}
