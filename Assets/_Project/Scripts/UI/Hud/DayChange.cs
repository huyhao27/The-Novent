namespace Novent.UI.Hud
{
    /// <summary>
    /// The night between two days as a clock: dark, the number turns, a moment to read, light again.
    /// The caller asks the game for the new day when IsAsking turns true.
    /// </summary>
    public sealed class DayChange
    {
        public const float FadeInSeconds = 0.6f;
        public const float TurnSeconds = 0.7f;
        public const float ReadSeconds = 1.6f;
        public const float FadeOutSeconds = 0.8f;
        public const float HurriedFadeOutSeconds = 0.2f;

        /// <summary>The press that went to bed must not end the night as well.</summary>
        public const float DeafSeconds = 1f;

        /// <summary>A guest's request takes a moment to reach the host and come back.</summary>
        public const float AnswerSeconds = 3f;

        private Stage _stage = Stage.Done;
        private float _time;
        private float _total;
        private bool _isWaitingForPress;
        private float _fadeOut;

        private enum Stage
        {
            Darkening,
            Asking,
            Turned,
            Clearing,
            Done
        }

        public bool IsAsking => _stage == Stage.Asking;

        public bool IsDone => _stage == Stage.Done;

        /// <summary>True while light comes back.</summary>
        public bool IsClearing => _stage == Stage.Clearing;

        public float Darkness => _stage switch
        {
            Stage.Darkening => Ratio(_time, FadeInSeconds),
            Stage.Clearing => 1f - Ratio(_time, _fadeOut),
            Stage.Done => 0f,
            _ => 1f
        };

        /// <summary>0 = the old number, 0.5 = edge on, 1 = the new number.</summary>
        public float Turn { get; private set; }

        /// <param name="isTurned">The day has changed already, e.g. a teammate went to bed: no waiting in the dark.</param>
        public void Begin(bool isTurned = false)
        {
            _total = 0f;
            _isWaitingForPress = false;
            Turn = 0f;
            Go(isTurned ? Stage.Turned : Stage.Darkening);
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            _total += deltaTime;
            switch (_stage)
            {
                case Stage.Darkening when _time >= FadeInSeconds:
                    Go(Stage.Asking);
                    break;
                case Stage.Asking when _time >= AnswerSeconds:
                    Clear(HurriedFadeOutSeconds);
                    break;
                case Stage.Turned:
                    Turn = Ratio(_time, TurnSeconds);
                    if (_time >= ReadSeconds && !_isWaitingForPress)
                    {
                        Clear(FadeOutSeconds);
                    }
                    break;
                case Stage.Clearing when _time >= _fadeOut:
                    Go(Stage.Done);
                    break;
            }
        }

        /// <summary>The new day is here.</summary>
        public void Confirm()
        {
            if (_stage == Stage.Asking)
            {
                Go(Stage.Turned);
            }
        }

        /// <summary>Bad news stays until the player has seen it.</summary>
        public void WaitForPress()
        {
            _isWaitingForPress = true;
        }

        public void Press()
        {
            if (_stage == Stage.Turned && _total >= DeafSeconds)
            {
                Turn = 1f;
                Clear(HurriedFadeOutSeconds);
            }
        }

        private void Clear(float seconds)
        {
            _fadeOut = seconds;
            Go(Stage.Clearing);
        }

        private void Go(Stage stage)
        {
            _stage = stage;
            _time = 0f;
        }

        private static float Ratio(float time, float seconds)
        {
            return time >= seconds ? 1f : time / seconds;
        }
    }
}
