using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>A value on its way to a target, fast at first: 63 % after the given seconds.</summary>
    public struct Fader
    {
        private const float SnapDistance = 0.0005f;

        private float _seconds;

        public Fader(float value)
        {
            Value = value;
            Target = value;
            _seconds = 0f;
        }

        public float Value { get; private set; }

        public float Target { get; private set; }

        public void To(float target, float seconds)
        {
            Target = target;
            _seconds = seconds;
        }

        public void Step(float deltaTime)
        {
            if (Value == Target)
            {
                return;
            }
            Value = _seconds > 0f ? Target + (Value - Target) * Mathf.Exp(-deltaTime / _seconds) : Target;
            if (Mathf.Abs(Value - Target) < SnapDistance)
            {
                Value = Target;
            }
        }
    }
}
