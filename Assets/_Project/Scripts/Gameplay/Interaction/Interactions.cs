using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;

namespace Novent.Gameplay.Interaction
{
    /// <summary>
    /// Each step: collect what is in reach, offer the best option per button, then run presses and the
    /// single hold. A button that just did something must be released before it does anything else.
    /// </summary>
    public sealed class Interactions : IInteractions, ISimulationSystem
    {
        private const int ButtonCount = 4;

        // Which hold starts when several keys are held at once.
        private static readonly InteractionButton[] s_holdOrder =
        {
            InteractionButton.Recall,
            InteractionButton.Bottle,
            InteractionButton.Share,
            InteractionButton.Interact,
        };

        private readonly IPlayerCommands _commands;
        private readonly List<IInteractionProvider> _providers = new();
        private readonly List<InteractionOption> _options = new();
        private readonly List<IInteractionProvider> _owners = new();
        private readonly List<InteractionOption> _prompts = new(ButtonCount);
        private readonly int[] _best = new int[ButtonCount];
        private readonly bool[] _isHeld = new bool[ButtonCount];
        private readonly bool[] _isPressed = new bool[ButtonCount];
        private readonly bool[] _isLocked = new bool[ButtonCount];

        private bool _isHolding;
        private InteractionOption _holdOption;
        private IInteractionProvider _holdProvider;
        private IProgressiveHold _progressiveHold;
        private int _holdSteps;
        private float _holdProgress;

        public Interactions(IPlayerCommands commands)
        {
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        public IReadOnlyList<InteractionOption> Prompts => _prompts;

        public InteractionHold? Hold => _isHolding ? new InteractionHold(_holdOption, _holdProgress) : null;

        public IInteractionActor Actor { get; private set; }

        public int Order => SimulationOrder.Interaction;

        public bool IsRunning => true;

        public void SetActor(IInteractionActor actor)
        {
            if (Actor == actor)
            {
                return;
            }
            Cancel();
            _prompts.Clear();
            Actor = actor;
        }

        public void AddProvider(IInteractionProvider provider)
        {
            if (provider == null)
            {
                throw new ArgumentNullException(nameof(provider));
            }
            if (!_providers.Contains(provider))
            {
                _providers.Add(provider);
            }
        }

        public void RemoveProvider(IInteractionProvider provider)
        {
            _providers.Remove(provider);
            if (_isHolding && _holdProvider == provider)
            {
                EndHold();
            }
        }

        public void Interrupt(InteractionInterrupts cause)
        {
            // A heavy hit is a hit too, so it also breaks what any hit breaks.
            if ((cause & InteractionInterrupts.HeavyHit) != 0)
            {
                cause |= InteractionInterrupts.AnyHit;
            }
            if (_isHolding && (_holdOption.Interrupts & cause) != 0)
            {
                EndHold();
            }
        }

        public void Cancel()
        {
            EndHold();
            for (var i = 0; i < ButtonCount; i++)
            {
                _isLocked[i] = true;
            }
        }

        public void Step(float deltaTime)
        {
            ReadButtons(_commands.Current);
            Collect();
            if (Actor == null)
            {
                return;
            }

            // E always calls off a recall or a bottle, whether or not there is something for E to do.
            if (_isHolding && _holdOption.Button != InteractionButton.Interact
                && _isPressed[(int)InteractionButton.Interact])
            {
                _isLocked[(int)_holdOption.Button] = true;
                EndHold();
            }

            if (!Actor.CanInteract)
            {
                EndHold();
                return;
            }

            if (_isHolding && !CanKeepHolding())
            {
                EndHold();
            }
            if (Press())
            {
                return;
            }
            if (!_isHolding)
            {
                StartHold();
            }
            if (_isHolding)
            {
                Advance(deltaTime);
            }
        }

        private void ReadButtons(in PlayerCommand command)
        {
            SetButton(InteractionButton.Interact, command.InteractHeld, command.InteractPressed);
            SetButton(InteractionButton.Recall, command.RecallHeld);
            SetButton(InteractionButton.Bottle, command.BottleHeld);
            SetButton(InteractionButton.Share, command.ShareHeld);
        }

        private void SetButton(InteractionButton button, bool isHeld)
        {
            SetButton(button, isHeld, isHeld && !_isHeld[(int)button]);
        }

        private void SetButton(InteractionButton button, bool isHeld, bool isPressed)
        {
            var index = (int)button;
            _isHeld[index] = isHeld;
            _isPressed[index] = isPressed;
            // A fresh press proves the key was let go, even if that happened between two steps.
            if (!isHeld || isPressed)
            {
                _isLocked[index] = false;
            }
        }

        private void Collect()
        {
            _options.Clear();
            _owners.Clear();
            _prompts.Clear();
            if (Actor == null || Actor is IFlyer { UsesHostOxygen: true, CanInteract: false })
            {
                return;
            }

            for (var i = 0; i < _providers.Count; i++)
            {
                var provider = _providers[i];
                provider.Collect(Actor, _options);
                while (_owners.Count < _options.Count)
                {
                    _owners.Add(provider);
                }
            }

            for (var i = 0; i < ButtonCount; i++)
            {
                _best[i] = -1;
            }
            for (var i = 0; i < _options.Count; i++)
            {
                var button = (int)_options[i].Button;
                if (_best[button] < 0 || IsBetter(_options[i], _options[_best[button]]))
                {
                    _best[button] = i;
                }
            }
            for (var i = 0; i < ButtonCount; i++)
            {
                if (_best[i] >= 0)
                {
                    AddPrompt(_options[_best[i]]);
                }
            }
        }

        private bool IsBetter(in InteractionOption option, in InteractionOption other)
        {
            if (option.Priority != other.Priority)
            {
                return option.Priority > other.Priority;
            }
            return (option.Position - Actor.Position).sqrMagnitude < (other.Position - Actor.Position).sqrMagnitude;
        }

        private void AddPrompt(in InteractionOption option)
        {
            var index = 0;
            while (index < _prompts.Count && _prompts[index].Priority >= option.Priority)
            {
                index++;
            }
            _prompts.Insert(index, option);
        }

        private bool CanKeepHolding()
        {
            return _isHeld[(int)_holdOption.Button]
                && !IsDashBlocked(_holdOption)
                && _holdProvider.CanContinue(Actor, _holdOption);
        }

        private bool IsDashBlocked(in InteractionOption option)
        {
            return Actor.IsDashing && (option.Interrupts & InteractionInterrupts.Dash) != 0;
        }

        // Instant options. At most one per step: completing it may change what else is in reach.
        private bool Press()
        {
            for (var i = 0; i < ButtonCount; i++)
            {
                var index = _best[i];
                if (index < 0 || !_isPressed[i] || _isLocked[i])
                {
                    continue;
                }
                var option = _options[index];
                if (option.HoldSeconds > 0f || !option.Availability.IsOk || IsDashBlocked(option))
                {
                    continue;
                }
                _isLocked[i] = true;
                _owners[index].Complete(Actor, option);
                return true;
            }
            return false;
        }

        private void StartHold()
        {
            foreach (var button in s_holdOrder)
            {
                var index = _best[(int)button];
                if (index < 0 || !_isHeld[(int)button] || _isLocked[(int)button])
                {
                    continue;
                }
                var option = _options[index];
                if (option.HoldSeconds <= 0f || !option.Availability.IsOk || IsDashBlocked(option))
                {
                    continue;
                }
                _isHolding = true;
                _holdOption = option;
                _holdProvider = _owners[index];
                _holdSteps = 0;
                _holdProgress = 0f;
                if (_holdProvider is IProgressiveHold progressive && progressive.OwnsProgress(option))
                {
                    _progressiveHold = progressive;
                    progressive.BeginHold(Actor, option);
                }
                return;
            }
        }

        private void Advance(float deltaTime)
        {
            if (_progressiveHold != null)
            {
                _holdProgress = _progressiveHold.ReadProgress(Actor, _holdOption);
                if (_holdProgress >= 1f)
                {
                    EndHold();
                }
                return;
            }

            // Counted in whole steps so a 2 s hold is exactly 100 steps, with no float drift.
            var needed = Math.Max(1, (int)Math.Round(_holdOption.HoldSeconds / deltaTime));
            _holdSteps++;
            _holdProgress = Math.Min(1f, (float)_holdSteps / needed);
            if (_holdSteps < needed)
            {
                return;
            }

            var option = _holdOption;
            var provider = _holdProvider;
            _isLocked[(int)option.Button] = true;
            // Cleared first: completing may teleport the actor, which cancels holds.
            EndHold();
            provider.Complete(Actor, option);
        }

        private void EndHold()
        {
            var progressive = _progressiveHold;
            var cancelledRecall = _isHolding && _holdOption.Kind == InteractionKinds.Recall && _holdProgress < 1f;
            _isHolding = false;
            _holdProvider = null;
            _progressiveHold = null;
            _holdProgress = 0f;
            if (progressive != null)
            {
                _isLocked[(int)_holdOption.Button] = true;
                progressive.EndHold(Actor, _holdOption);
            }
            if (cancelledRecall && Actor != null)
            {
                EventBus<RecallCancelledEvent>.Publish(new RecallCancelledEvent(Actor.Owner, Actor.Position));
            }
        }
    }
}
