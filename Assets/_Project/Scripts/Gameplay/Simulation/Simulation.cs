using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Simulation;

namespace Novent.Gameplay.Simulation
{
    /// <summary>Fixed-step runner. Feed it frame time with Advance; it runs the whole steps that fit.</summary>
    public sealed class Simulation : ISimulation
    {
        public const float DefaultStepSeconds = 0.02f;
        public const int DefaultMaxStepsPerFrame = 5;

        // Absorbs float drift, so frames that add up to one step still run it.
        private const float Epsilon = 1e-6f;

        private readonly int _maxSteps;
        private readonly Func<bool> _canPause;
        private readonly List<ISimulationSystem> _systems = new();
        private readonly List<ISimulationSystem> _added = new();
        private readonly HashSet<object> _pauses = new();
        private readonly HashSet<object> _audioPauses = new();
        private float _accumulated;
        private bool _isStepping;

        public Simulation(float stepSeconds = DefaultStepSeconds, int maxStepsPerFrame = DefaultMaxStepsPerFrame,
            Func<bool> canPause = null)
        {
            if (stepSeconds <= 0f || maxStepsPerFrame < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(stepSeconds));
            }
            StepSeconds = stepSeconds;
            _maxSteps = maxStepsPerFrame;
            _canPause = canPause ?? (() => true);
        }

        public float StepSeconds { get; }

        public long Tick { get; private set; }

        public float InterpolationAlpha => Math.Min(1f, Math.Max(0f, _accumulated / StepSeconds));

        public bool IsPaused => _pauses.Count > 0 && _canPause();

        public bool IsPausedForAudio => _audioPauses.Count > 0 && _canPause();

        public void SetPaused(object token, bool isPaused, bool affectsAudio = true)
        {
            if (token == null)
            {
                throw new ArgumentNullException(nameof(token));
            }
            if (isPaused)
            {
                _pauses.Add(token);
            }
            else
            {
                _pauses.Remove(token);
            }
            if (isPaused && affectsAudio)
            {
                _audioPauses.Add(token);
            }
            else
            {
                _audioPauses.Remove(token);
            }
        }

        public void Add(ISimulationSystem system)
        {
            if (system == null)
            {
                throw new ArgumentNullException(nameof(system));
            }
            if (_systems.Contains(system) || _added.Contains(system))
            {
                return;
            }
            // A system added by another one joins from the next step, so a step never runs half a set.
            if (_isStepping)
            {
                _added.Add(system);
            }
            else
            {
                Insert(system);
            }
        }

        public void Remove(ISimulationSystem system)
        {
            _added.Remove(system);
            var index = _systems.IndexOf(system);
            if (index < 0)
            {
                return;
            }
            // The list is being walked: leave a hole and close it after the step.
            if (_isStepping)
            {
                _systems[index] = null;
            }
            else
            {
                _systems.RemoveAt(index);
            }
        }

        /// <summary>Runs the steps that fit in the elapsed time and returns how many ran.</summary>
        public int Advance(float seconds)
        {
            if (IsPaused)
            {
                return 0;
            }
            // After a hitch or a hidden window the excess is dropped instead of being caught up.
            _accumulated += Math.Min(Math.Max(seconds, 0f), StepSeconds * _maxSteps);
            var ran = 0;
            while (_accumulated >= StepSeconds - Epsilon && ran < _maxSteps && !IsPaused)
            {
                _accumulated -= StepSeconds;
                ran++;
                StepOnce();
            }
            if (_accumulated >= StepSeconds)
            {
                _accumulated = 0f;
            }
            return ran;
        }

        public void StepOnce()
        {
            if (IsPaused || _isStepping)
            {
                return;
            }
            _isStepping = true;
            try
            {
                Tick++;
                for (var i = 0; i < _systems.Count; i++)
                {
                    var system = _systems[i];
                    if (system != null && system.IsRunning)
                    {
                        system.Step(StepSeconds);
                    }
                }
            }
            finally
            {
                _isStepping = false;
                ApplyChanges();
            }
        }

        private void ApplyChanges()
        {
            for (var i = _systems.Count - 1; i >= 0; i--)
            {
                if (_systems[i] == null)
                {
                    _systems.RemoveAt(i);
                }
            }
            for (var i = 0; i < _added.Count; i++)
            {
                Insert(_added[i]);
            }
            _added.Clear();
        }

        // Equal orders keep the order they were added in.
        private void Insert(ISimulationSystem system)
        {
            var index = _systems.Count;
            while (index > 0 && _systems[index - 1].Order > system.Order)
            {
                index--;
            }
            _systems.Insert(index, system);
        }
    }
}
