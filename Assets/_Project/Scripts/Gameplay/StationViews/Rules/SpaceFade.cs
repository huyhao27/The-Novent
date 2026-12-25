using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>One space is shown at a time; walking into the next one lets the last fade out.</summary>
    public sealed class SpaceFade
    {
        private string _last;
        private float _share = 1f;

        public string Current { get; private set; }

        public void Show(string spaceId)
        {
            if (spaceId == Current)
            {
                return;
            }
            _last = Current;
            _share = _last != null ? 0f : 1f;
            Current = spaceId;
        }

        /// <param name="seconds">Zero shows the space at once.</param>
        public void Step(float deltaTime, float seconds)
        {
            _share = seconds > 0f ? Mathf.Min(1f, _share + deltaTime / seconds) : 1f;
        }

        /// <summary>How much of a space is to be seen, 0-1.</summary>
        public float ShareOf(string spaceId)
        {
            return spaceId == Current ? _share : spaceId == _last ? 1f - _share : 0f;
        }
    }
}
