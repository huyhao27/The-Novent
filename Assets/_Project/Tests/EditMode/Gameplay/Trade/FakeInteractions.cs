using System.Collections.Generic;
using Novent.Gameplay.Shared.Interaction;

namespace Novent.Tests.Gameplay.Trade
{
    /// <summary>One provider, one button: press, hold, release.</summary>
    internal sealed class FakeInteractions : IInteractions
    {
        private readonly List<InteractionOption> _options = new();
        private IInteractionProvider _provider;
        private InteractionHold? _hold;
        private float _held;
        private bool _isLatched;

        public IReadOnlyList<InteractionOption> Prompts => _options;

        public InteractionHold? Hold => _hold;

        public IInteractionActor Actor { get; private set; }

        public bool HasProvider => _provider != null;

        public void SetActor(IInteractionActor actor) => Actor = actor;

        public void AddProvider(IInteractionProvider provider) => _provider = provider;

        public void RemoveProvider(IInteractionProvider provider) => _provider = null;

        public void Interrupt(InteractionInterrupts cause)
        {
        }

        public void Cancel()
        {
            _hold = null;
            _held = 0f;
        }

        public void Step(bool isKeyDown, float deltaTime)
        {
            _options.Clear();
            _provider?.Collect(Actor, _options);
            if (!isKeyDown)
            {
                _isLatched = false;
                Cancel();
                return;
            }
            if (_isLatched || _options.Count == 0)
            {
                Cancel();
                return;
            }
            var option = _options[0];
            _held += deltaTime;
            _hold = new InteractionHold(option, option.HoldSeconds > 0f ? _held / option.HoldSeconds : 1f);
            if (_held >= option.HoldSeconds)
            {
                _provider.Complete(Actor, option);
                _isLatched = true;
                Cancel();
            }
        }
    }
}
