using Novent.Core.Session;
using UnityEngine;

namespace Novent.Gameplay.Shared.Interaction
{
    /// <summary>Who is interacting: the flyer outside, the walker in the station and the port.</summary>
    public interface IInteractionActor
    {
        PlayerId Owner { get; }

        Vector2 Position { get; }

        /// <summary>False while stunned or dead: the hold breaks and nothing starts.</summary>
        bool CanInteract { get; }

        bool IsDashing { get; }
    }
}
