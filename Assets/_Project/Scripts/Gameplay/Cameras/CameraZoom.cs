using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>Eases the view height from one size to another.</summary>
    public sealed class CameraZoom
    {
        private float _from;
        private float _elapsed;
        private float _seconds;

        public CameraZoom(float size)
        {
            Size = Goal = _from = size;
        }

        public float Size { get; private set; }

        public float Goal { get; private set; }

        public void MoveTo(float size, float seconds)
        {
            _from = Size;
            Goal = size;
            _elapsed = 0f;
            _seconds = seconds;
            Step(0f);
        }

        public void Step(float deltaTime)
        {
            _elapsed += deltaTime;
            Size = _seconds > 0f ? Mathf.SmoothStep(_from, Goal, _elapsed / _seconds) : Goal;
        }
    }
}
