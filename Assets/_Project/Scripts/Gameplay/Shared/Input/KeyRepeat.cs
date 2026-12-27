namespace Novent.Gameplay.Shared.Input
{
    /// <summary>A held key counts once at once, and again and again after a moment.</summary>
    public struct KeyRepeat
    {
        public const float DelaySeconds = 0.4f;
        public const float RepeatSeconds = 0.12f;

        private bool _isHeld;
        private float _next;

        /// <param name="time">Seconds on any steady clock.</param>
        public bool Step(bool isHeld, float time)
        {
            var isNew = isHeld && !_isHeld;
            _isHeld = isHeld;
            if (!isNew && (!isHeld || time < _next))
            {
                return false;
            }
            _next = time + (isNew ? DelaySeconds : RepeatSeconds);
            return true;
        }
    }
}
