using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>White flash for one Scrapmaw part, usable with a sprite or a model.</summary>
    public struct BossHitFlash
    {
        private const float Interval = 0.34f;
        private const float Duration = 0.16f;
        private const float Fade = 0.10f;
        private const float Peak = 0.85f;

        private float _started;
        private bool _hasFlashed;

        public void Hit(float time)
        {
            if (!_hasFlashed || time - _started >= Interval)
            {
                _started = time;
                _hasFlashed = true;
            }
        }

        public float WhiteAt(float time, bool isReduced)
        {
            var elapsed = time - _started;
            return _hasFlashed && elapsed >= 0f && elapsed < Duration
                ? Peak * Mathf.Min(1f, (Duration - elapsed) / Fade) * (isReduced ? 0.5f : 1f)
                : 0f;
        }
    }
}
