namespace Novent.Gameplay.TripViews
{
    /// <summary>When a dashing flyer leaves its picture behind: at the start and once more shortly after.</summary>
    public struct DashTrail
    {
        private const float SecondAfter = 0.09f;

        private bool _wasDashing;
        private float _untilSecond;

        /// <returns>True in the frames that leave a picture.</returns>
        public bool Step(bool isDashing, float deltaTime)
        {
            var isStart = isDashing && !_wasDashing;
            _wasDashing = isDashing;
            if (isStart)
            {
                _untilSecond = SecondAfter;
                return true;
            }
            if (_untilSecond <= 0f)
            {
                return false;
            }

            _untilSecond -= deltaTime;
            return _untilSecond <= 0f && isDashing;
        }
    }
}
