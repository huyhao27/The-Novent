using Novent.Core.Session;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Tests.Gameplay.Trade
{
    /// <summary>Stands wherever the test puts it.</summary>
    internal sealed class FakeWalker : IWalker
    {
        public IMapGeometry Room { get; private set; }

        public PlayerId Owner => PlayerId.Local;

        public Vector2 Position { get; set; }

        public bool CanInteract => true;

        public bool IsDashing => false;

        public bool IsActive { get; private set; }

        public Vector2 PreviousPosition => Position;

        public Vector2 Velocity => default;

        public Vector2 Facing { get; private set; }

        public float StepRate => 0f;

        public bool IsCarrying { get; set; }

        public bool IsMovementEnabled { get; set; } = true;

        public void Enter(IMapGeometry room, Vector2 position, Vector2 facing, WalkPace pace = WalkPace.Station)
        {
            Room = room;
            Position = position;
            Facing = facing;
            IsActive = true;
        }

        public void Leave()
        {
            IsActive = false;
        }
    }
}
