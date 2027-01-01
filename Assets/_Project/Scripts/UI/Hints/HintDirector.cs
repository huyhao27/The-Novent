using System;
using System.Collections.Generic;

namespace Novent.UI.Hints
{
    /// <summary>Picks at most one hint at a time and remembers what was learned.</summary>
    public sealed class HintDirector
    {
        /// <summary>A hint nobody acted on for this long starts to blink.</summary>
        private const float BlinkAfterSeconds = 20f;

        private readonly HintMemory _memory;
        private readonly IReadOnlyList<HintStep> _steps;
        private readonly HashSet<string> _doneThisTrip = new();
        private readonly Dictionary<string, float> _shownSeconds = new();

        public HintDirector(HintMemory memory, IReadOnlyList<HintStep> steps)
        {
            _memory = memory ?? throw new ArgumentNullException(nameof(memory));
            _steps = steps ?? throw new ArgumentNullException(nameof(steps));
        }

        /// <summary>Null = nothing to say.</summary>
        public HintStep Current { get; private set; }

        public bool IsBlinking => Current != null && Current.Seconds <= 0f && ShownSeconds(Current) > BlinkAfterSeconds;

        public void StartTrip()
        {
            _doneThisTrip.Clear();
        }

        public void Tick(HintFacts facts, float deltaTime)
        {
            Current = null;
            foreach (var step in _steps)
            {
                if (IsDone(step) || (step.After != null && !_memory.Knows(step.After)))
                {
                    continue;
                }
                if (step.Learned != null && step.Learned(facts))
                {
                    _memory.Learn(step.Id);
                }
                else if ((Current == null || (Current.IsSilent && !step.IsSilent)) && step.When(facts))
                {
                    Current = step;
                }
            }
            if (Current == null)
            {
                return;
            }
            var seconds = ShownSeconds(Current) + deltaTime;
            _shownSeconds[Current.Id] = seconds;
            if (Current.Seconds > 0f && seconds >= Current.Seconds)
            {
                Finish(Current);
                Current = null;
            }
        }

        private void Finish(HintStep step)
        {
            if (step.IsPerTrip)
            {
                _doneThisTrip.Add(step.Id);
                _shownSeconds.Remove(step.Id);
            }
            else
            {
                _memory.Learn(step.Id);
            }
        }

        private bool IsDone(HintStep step)
        {
            return _doneThisTrip.Contains(step.Id) || _memory.Knows(step.Id);
        }

        private float ShownSeconds(HintStep step)
        {
            return _shownSeconds.TryGetValue(step.Id, out var seconds) ? seconds : 0f;
        }
    }
}
