using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>Two short displacements of the picture: a tremble on screen and a push along the plane.</summary>
    public sealed class CameraShake
    {
        // Not multiples of each other, so the tremble never settles into a straight line.
        private const float SideFrequency = 71f;
        private const float RiseFrequency = 83f;

        private float _shakeDistance;
        private float _shakeSeconds;
        private float _shakeLeft;
        private Vector2 _kick;
        private float _kickSeconds;
        private float _kickLeft;
        private float _time;

        /// <summary>u to the right and up on screen.</summary>
        public Vector2 ScreenOffset
        {
            get
            {
                var strength = ShakeStrength;
                return new Vector2(Mathf.Sin(_time * SideFrequency), Mathf.Cos(_time * RiseFrequency)) * strength;
            }
        }

        /// <summary>u on the play plane.</summary>
        public Vector2 PlaneOffset => _kickLeft > 0f ? _kick * (_kickLeft / _kickSeconds) : Vector2.zero;

        private float ShakeStrength => _shakeLeft > 0f ? _shakeDistance * (_shakeLeft / _shakeSeconds) : 0f;

        public void Shake(float distance, float seconds)
        {
            if (seconds <= 0f || distance <= ShakeStrength)
            {
                return;
            }
            _shakeDistance = distance;
            _shakeSeconds = seconds;
            _shakeLeft = seconds;
        }

        public void Kick(Vector2 offset, float seconds)
        {
            if (seconds <= 0f)
            {
                return;
            }
            _kick = offset;
            _kickSeconds = seconds;
            _kickLeft = seconds;
        }

        public void Step(float deltaTime)
        {
            _time += deltaTime;
            _shakeLeft = Mathf.Max(0f, _shakeLeft - deltaTime);
            _kickLeft = Mathf.Max(0f, _kickLeft - deltaTime);
        }
    }
}
