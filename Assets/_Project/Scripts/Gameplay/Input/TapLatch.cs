namespace Novent.Gameplay.Input
{
    /// <summary>
    /// Holds one key down for the player: a press starts it; the next press, the end of the work, or
    /// nothing to work on lets go.
    /// </summary>
    public sealed class TapLatch
    {
        /// <summary>How long a press may wait for its work to start.</summary>
        public const float StartSeconds = 0.3f;

        private bool _isOn;
        private bool _hasWorked;
        private float _waited;

        /// <summary>Call once per simulation step.</summary>
        /// <param name="isWorking">What this key drives is running.</param>
        /// <returns>Whether the key counts as held in this step.</returns>
        public bool Step(bool isPressed, bool isWorking, float deltaTime)
        {
            if (isPressed)
            {
                _isOn = !_isOn;
                _hasWorked = false;
                _waited = 0f;
                return _isOn;
            }
            if (!_isOn)
            {
                return false;
            }
            if (isWorking)
            {
                _hasWorked = true;
                return true;
            }
            _waited += deltaTime;
            _isOn = !_hasWorked && _waited <= StartSeconds;
            return _isOn;
        }

        public void Release()
        {
            _isOn = false;
        }
    }
}
