using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Gameplay.Shared.Player
{
    /// <summary>The local player on foot, in the station and the port.</summary>
    public interface IWalker : IInteractionActor
    {
        bool IsActive { get; }

        Vector2 PreviousPosition { get; }

        Vector2 Velocity { get; }

        Vector2 Facing { get; }

        /// <summary>Double steps per second at the current speed, for the walk animation.</summary>
        float StepRate { get; }

        /// <summary>Slower while carrying a crate.</summary>
        bool IsCarrying { get; set; }

        /// <summary>Starts walking inside a room. Movement comes from IPlayerCommands.</summary>
        void Enter(IMapGeometry room, Vector2 position, Vector2 facing, WalkPace pace = WalkPace.Station);

        void Leave();

        /// <summary>False freezes the walker (a panel is open).</summary>
        bool IsMovementEnabled { get; set; }
    }
}
