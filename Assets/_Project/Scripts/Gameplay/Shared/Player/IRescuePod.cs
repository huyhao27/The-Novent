using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>A cryo pod with a sleeping crew member, towed home on a rope.</summary>
    public interface IRescuePod
    {
        string Id { get; }

        string SceneId { get; }

        Vector2 Position { get; }

        Vector2 PreviousPosition { get; }

        bool IsTowed { get; }
    }
}
