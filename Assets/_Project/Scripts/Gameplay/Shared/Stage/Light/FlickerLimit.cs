using System.Collections.Generic;
using Novent.Gameplay.Shared.Looks;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Lets only a few lamps change within a second, so a room full of broken ones never strobes. An answer
    /// holds for the whole change.
    /// </summary>
    public sealed class FlickerLimit
    {
        /// <summary>More changes a second than this can trigger seizures.</summary>
        public const int MostPerSecond = 3;

        private const float WindowSeconds = 1f;
        // The eye takes changes this close together for one.
        private const float SameMoment = 0.05f;

        private readonly Dictionary<(LightSourceDef, LampChange), Answer> _answers = new();
        private readonly List<float> _changes = new();
        private LightSourceDef _lastFlash;
        private float _lastFlashAt;

        /// <param name="beat">With step: which change this is. The same one always gets the same answer.</param>
        public bool Allows(LightSourceDef lamp, LampChange kind, int beat, int step, float time)
        {
            var key = (lamp, kind);
            var isKnown = _answers.TryGetValue(key, out var last);
            if (isKnown && last.Beat == beat && last.Step == step)
            {
                return last.IsAllowed;
            }

            if (_changes.Count > 0 && _changes[_changes.Count - 1] > time)
            {
                Forget();
            }

            while (_changes.Count > 0 && _changes[0] <= time - WindowSeconds)
            {
                _changes.RemoveAt(0);
            }

            var isFlash = kind == LampChange.Flicker && lamp.Flicker.IsFlash;
            var isBurstAllowed = !isKnown || last.Beat != beat || last.IsBurstAllowed;
            if (isFlash && step == 0)
            {
                isBurstAllowed = _lastFlash == null || _lastFlash == lamp || time - _lastFlashAt >= lamp.Flicker.MinSpacing;
            }

            var isAllowed = isBurstAllowed && TryCount(time);
            if (isAllowed && isFlash)
            {
                _lastFlash = lamp;
                _lastFlashAt = time;
            }

            _answers[key] = new Answer { Beat = beat, Step = step, IsBurstAllowed = isBurstAllowed, IsAllowed = isAllowed };
            return isAllowed;
        }

        public void Clear()
        {
            _answers.Clear();
            Forget();
        }

        private bool TryCount(float time)
        {
            if (_changes.Count > 0 && time - _changes[_changes.Count - 1] < SameMoment)
            {
                return true;
            }

            if (_changes.Count >= MostPerSecond)
            {
                return false;
            }

            _changes.Add(time);
            return true;
        }

        private void Forget()
        {
            _changes.Clear();
            _lastFlash = null;
        }

        private struct Answer
        {
            public int Beat;
            public int Step;
            public bool IsBurstAllowed;
            public bool IsAllowed;
        }
    }
}
