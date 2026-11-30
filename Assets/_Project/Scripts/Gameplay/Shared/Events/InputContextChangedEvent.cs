using Novent.Gameplay.Shared.Input;

namespace Novent.Gameplay.Shared.Events
{
    /// <summary>The live input context changed on this machine (e.g. a panel opened over flight).</summary>
    public readonly struct InputContextChangedEvent
    {
        public InputContextChangedEvent(InputContext previous, InputContext current)
        {
            Previous = previous;
            Current = current;
        }

        public InputContext Previous { get; }
        public InputContext Current { get; }
    }
}
