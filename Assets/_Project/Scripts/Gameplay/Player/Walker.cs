using System;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>The local player on foot. No inertia: indoors the character does exactly what the keys say.</summary>
    public sealed class Walker : IWalker, ISimulationSystem
    {
        private readonly PlayerNumbers _numbers;
        private readonly IInteractions _interactions;
        private readonly Func<INetSession> _session;
        private readonly IPlayerCommands _commands;

        private IMapGeometry _room;

        public Walker(
            PlayerNumbers numbers, IInteractions interactions, Func<INetSession> session, IPlayerCommands commands)
        {
            _numbers = numbers ?? throw new ArgumentNullException(nameof(numbers));
            _interactions = interactions ?? throw new ArgumentNullException(nameof(interactions));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
        }

        public int Order => SimulationOrder.Player;

        public bool IsRunning => IsActive;

        public bool IsActive => _room != null;

        public PlayerId Owner { get; private set; }

        public Vector2 Position { get; private set; }

        public Vector2 PreviousPosition { get; private set; }

        public Vector2 Velocity { get; private set; }

        public Vector2 Facing { get; private set; } = Vector2.up;

        public bool IsMovementEnabled { get; set; } = true;

        public bool CanInteract => IsActive && IsMovementEnabled;

        public bool IsDashing => false;

        public void Enter(IMapGeometry room, Vector2 position, Vector2 facing)
        {
            _room = room ?? throw new ArgumentNullException(nameof(room));
            Owner = _session().LocalPlayer;
            Position = room.NearestFree(position, _numbers.BodyRadius);
            PreviousPosition = Position;
            Velocity = Vector2.zero;
            IsMovementEnabled = true;
            if (facing != Vector2.zero)
            {
                Facing = facing.normalized;
            }
            _interactions.SetActor(this);
        }

        public void Leave()
        {
            if (!IsActive)
            {
                return;
            }
            _room = null;
            Velocity = Vector2.zero;
            PreviousPosition = Position;
            if (ReferenceEquals(_interactions.Actor, this))
            {
                _interactions.SetActor(null);
            }
        }

        public void Step(float deltaTime)
        {
            PreviousPosition = Position;
            var steer = IsMovementEnabled ? Vector2.ClampMagnitude(_commands.Current.Move, 1f) : Vector2.zero;
            if (steer == Vector2.zero)
            {
                Velocity = Vector2.zero;
                return;
            }
            Facing = steer.normalized;
            Position = _room.Sweep(
                Position, steer * (_numbers.WalkSpeed * deltaTime), _numbers.BodyRadius, _numbers.CornerCorrection).Position;
            // What it really covered, so the walk animation stops against a wall.
            Velocity = (Position - PreviousPosition) / deltaTime;
        }
    }
}
