using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>Where the middle of the screen is: a dead zone, then a smooth chase, then the bounds.</summary>
    public sealed class CameraFollow
    {
        private readonly CameraSettings _settings;
        private Vector2 _chased;
        private Vector2 _velocity;
        private Vector2 _lookAhead;

        public CameraFollow(CameraSettings settings)
        {
            _settings = settings;
        }

        public Vector2 Focus { get; private set; }

        public Rect? Bounds { get; set; }

        public void Snap(Vector2 target)
        {
            _chased = CameraFraming.Clamp(target, Bounds);
            _velocity = Vector2.zero;
            _lookAhead = Vector2.zero;
            Focus = _chased;
        }

        public void Step(Vector2 target, Vector2 lookAhead, float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            // Clamping the goal, not the result: the camera then eases into the edge instead of hitting it.
            var goal = CameraFraming.Clamp(Goal(target), Bounds);
            _chased = Vector2.SmoothDamp(_chased, goal, ref _velocity, _settings.SmoothTime, float.PositiveInfinity, deltaTime);
            var share = _settings.LookAheadTime > 0f ? 1f - Mathf.Exp(-deltaTime / _settings.LookAheadTime) : 1f;
            _lookAhead = Vector2.LerpUnclamped(_lookAhead, lookAhead, share);
            Focus = CameraFraming.Clamp(_chased + _lookAhead, Bounds);
        }

        private Vector2 Goal(Vector2 target)
        {
            var away = target - _chased;
            var distance = away.magnitude;
            return distance <= _settings.DeadZone
                ? _chased
                : _chased + away * ((distance - _settings.DeadZone) / distance);
        }
    }
}
