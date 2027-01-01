using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Where one foot stands on the floor while the clip plays: pinned while it bears weight, carried back onto
    /// the clip while it swings. The rules of web 164 nhan-vat/buoc.mjs, laid over a baked clip.
    /// </summary>
    public sealed class FootLock
    {
        /// <summary>The clips start this far into the web's walk: its right foot lands at 0, theirs here.</summary>
        public const float ClipLead = 0.24f;

        // u a planted foot may trail while walking (0.78 of FootContactLength) and while standing.
        private const float Reach = 0.39f;
        private const float Drift = 0.05f;
        private const float StepSeconds = 0.17f;
        private const float StepLift = 0.023f;

        private Vector2 _pin;
        private Vector2 _lifted;
        private Vector2 _offset;
        private float _seconds;
        private float _liftPhase;
        private bool _isByTime;
        private bool _isPlaced;

        public bool IsPlanted { get; private set; } = true;

        public void Reset()
        {
            _isPlaced = false;
            IsPlanted = true;
        }

        /// <param name="clip">Where the clip has the foot on the floor plane, world u.</param>
        /// <param name="phase">0 as this foot lands, 1 one double step later.</param>
        /// <param name="contact">Part of the double step it stays down.</param>
        /// <param name="lift">Extra height of a step made while standing, in body heights.</param>
        /// <returns>Where the foot belongs on the floor plane.</returns>
        public Vector2 Step(Vector2 clip, bool isWalking, float phase, float contact, bool isOtherPlanted, float deltaTime,
            out float lift)
        {
            lift = 0f;
            if (!_isPlaced)
            {
                _isPlaced = true;
                _pin = clip;
            }

            if (IsPlanted)
            {
                var trail = (_pin - clip).magnitude;
                if (isWalking ? phase < contact && trail <= Reach : trail <= Drift || !isOtherPlanted)
                {
                    return _pin;
                }

                IsPlanted = false;
                LiftFrom(_pin - clip, isWalking, phase);
            }
            else if (_isByTime == isWalking)
            {
                // Set off or stopped in the middle of a step: finish it the other way.
                LiftFrom(_lifted, isWalking, phase);
            }

            _seconds += deltaTime;
            var u = _isByTime ? _seconds / StepSeconds
                : phase < _liftPhase - 0.02f ? 1f : (phase - _liftPhase) / Mathf.Max(0.05f, 1f - _liftPhase);
            u = Mathf.Clamp01(u);
            if (u >= 1f)
            {
                IsPlanted = true;
                _pin = clip;
                return clip;
            }

            _lifted = _offset * (1f - u * u * (3f - 2f * u));
            if (_isByTime)
            {
                lift = StepLift * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f));
            }
            return clip + _lifted;
        }

        private void LiftFrom(Vector2 offset, bool isWalking, float phase)
        {
            _offset = _lifted = offset;
            _isByTime = !isWalking;
            _seconds = 0f;
            _liftPhase = isWalking ? Mathf.Min(phase, 0.9f) : 0f;
        }
    }
}
