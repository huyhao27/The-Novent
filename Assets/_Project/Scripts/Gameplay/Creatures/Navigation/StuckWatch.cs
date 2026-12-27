using UnityEngine;

namespace Novent.Gameplay.Creatures
{
    /// <summary>
    /// Compares, one stretch of time after another, how far an animal got with how far it swam. Sliding along a wall
    /// or trembling in a corner counts as stuck, a slow or curved way does not.
    /// </summary>
    public sealed class StuckWatch
    {
        private readonly float _stretchSeconds;
        private readonly float _blockedShare;
        private Vector2 _start;
        private float _elapsed;
        private float _wanted;

        public StuckWatch(float stretchSeconds, float blockedShare)
        {
            _stretchSeconds = stretchSeconds;
            _blockedShare = blockedShare;
        }

        /// <summary>How long it has been stuck; 0 while it gets on.</summary>
        public float Seconds { get; private set; }

        /// <summary>Adds one step. True when a stretch ended and it got nowhere.</summary>
        public bool Add(Vector2 from, Vector2 to, float wanted, float deltaTime)
        {
            if (_elapsed <= 0f)
            {
                _start = from;
            }
            _elapsed += deltaTime;
            _wanted += wanted;
            if (!StepTimer.HasReached(_elapsed, _stretchSeconds))
            {
                return false;
            }
            var isStuck = Vector2.Distance(_start, to) < _wanted * _blockedShare;
            Seconds = isStuck ? Seconds + _elapsed : 0f;
            _elapsed = 0f;
            _wanted = 0f;
            return isStuck;
        }

        /// <summary>It is trying something else.</summary>
        public void Forgive()
        {
            Seconds = 0f;
        }

        public void Restart()
        {
            Seconds = 0f;
            _elapsed = 0f;
            _wanted = 0f;
        }
    }
}
