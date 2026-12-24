using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Interaction
{
    /// <summary>
    /// A module's interactables. Adding a new kind of interactable means adding a provider; the
    /// interaction rules, prompts and progress bars stay as they are.
    /// </summary>
    public interface IInteractionProvider
    {
        /// <summary>Adds every option in reach of the actor. Called each step; do not allocate.</summary>
        void Collect(IInteractionActor actor, List<InteractionOption> options);

        /// <summary>True while a started hold may go on; lets a provider use a wider leave range than start range.</summary>
        bool CanContinue(IInteractionActor actor, in InteractionOption option);

        /// <summary>The press or full hold happened. Shared state changes go out as requests.</summary>
        void Complete(IInteractionActor actor, in InteractionOption option);
    }
}
