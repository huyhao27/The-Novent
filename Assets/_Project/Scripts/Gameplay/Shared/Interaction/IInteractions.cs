using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Interaction
{
    /// <summary>
    /// The local player's interactions: collects options from every provider, picks one per button, runs
    /// one hold at a time. Used outside, in the station and in the port. Per machine.
    /// </summary>
    public interface IInteractions
    {
        /// <summary>The best option per button this step, best first; at most one per InteractionButton.</summary>
        IReadOnlyList<InteractionOption> Prompts { get; }

        InteractionHold? Hold { get; }

        /// <summary>The actor being served, or null when no scene has one.</summary>
        IInteractionActor Actor { get; }

        void SetActor(IInteractionActor actor);

        void AddProvider(IInteractionProvider provider);

        void RemoveProvider(IInteractionProvider provider);

        /// <summary>A hit landed on the actor. Breaks the hold if its Interrupts say so.</summary>
        void Interrupt(InteractionInterrupts cause);

        /// <summary>Drops the hold and requires the key to be released first (scene change, teleport).</summary>
        void Cancel();
    }
}
