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
    /// <summary>The local player on foot, in the station and the port.</summary>
    public sealed class Walker : IWalker, ISimulationSystem
    {
        private readonly PlayerNumbers _numbers;
        private readonly IInteractions _interactions;
        private readonly Func<INetSession> _session;
        private readonly IPlayerCommands _commands;

        private readonly WalkGait _gait;

        private IMapGeometry _room;
        private WalkPace _pace;
        private Detour _detour;

        public Walker(
            PlayerNumbers numbers, IInteractions interactions, Func<INetSession> session, IPlayerCommands commands)
        {
            _numbers = numbers ?? throw new ArgumentNullException(nameof(numbers));
            _interactions = interactions ?? throw new ArgumentNullException(nameof(interactions));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _gait = new WalkGait(numbers);
        }

        public int Order => SimulationOrder.Player;

        public bool IsRunning => IsActive;

        public bool IsActive => _room != null;

        public PlayerId Owner { get; private set; }

        public Vector2 Position { get; private set; }

        public Vector2 PreviousPosition { get; private set; }

        public Vector2 Velocity { get; private set; }

        public Vector2 Facing { get; private set; } = Vector2.up;

        public float StepRate => Mathf.Lerp(
            _numbers.WalkCadence, _numbers.StrideCadence,
            Mathf.InverseLerp(_numbers.WalkSpeed, _numbers.JogSpeed, Velocity.magnitude));

        public bool IsCarrying { get; set; }

        public bool IsMovementEnabled { get; set; } = true;

        public bool CanInteract => IsActive && IsMovementEnabled;

        public bool IsDashing => false;

        public void Enter(IMapGeometry room, Vector2 position, Vector2 facing, WalkPace pace = WalkPace.Station)
        {
            _room = room ?? throw new ArgumentNullException(nameof(room));
            Owner = _session().LocalPlayer;
            Position = room.NearestFree(position, _numbers.BodyRadius);
            PreviousPosition = Position;
            Velocity = Vector2.zero;
            _pace = pace;
            _detour = null;
            _gait.Stop();
            IsCarrying = false;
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
            if (!IsMovementEnabled)
            {
                _gait.Stop();
                Velocity = Vector2.zero;
                return;
            }
            var command = _commands.Current;
            var steer = Vector2.ClampMagnitude(command.Move, 1f);
            _gait.Step(steer, command.RunHeld, FixedSpeed(), deltaTime);
            if (steer != Vector2.zero)
            {
                Facing = Turn(Facing, steer, _numbers.WalkTurnSpeed * deltaTime);
            }
            if (_gait.Drive == Vector2.zero)
            {
                Velocity = Vector2.zero;
                _detour?.Forget();
                return;
            }
            Move(_gait.Drive * deltaTime, deltaTime);
            // What it really covered, so the walk animation stops against a wall.
            Velocity = (Position - PreviousPosition) / deltaTime;
        }

        // Straight on, sliding along what is in the way; where that gets nowhere, round it.
        private void Move(Vector2 step, float deltaTime)
        {
            var straight = _room.Sweep(Position, step, _numbers.BodyRadius, _numbers.CornerCorrection).Position;
            var reach = step.magnitude;
            var push = step / reach;
            var isBlocked = Vector2.Distance(Position, straight) < reach * 0.5f;
            if (_pace == WalkPace.Station && (isBlocked || (_detour != null && _detour.IsUnderWay(push))))
            {
                _detour ??= new Detour(_room, _numbers.BodyRadius);
                if (_detour.TryHead(Position, push, reach, deltaTime, out var waypoint))
                {
                    var toward = Vector2.ClampMagnitude(waypoint - Position, reach);
                    Position = _room.Sweep(Position, toward, _numbers.BodyRadius, _numbers.CornerCorrection).Position;
                    return;
                }
            }
            Position = straight;
        }

        private float FixedSpeed()
        {
            if (_pace != WalkPace.Port)
            {
                return 0f;
            }
            return IsCarrying ? _numbers.PortSpeed * _numbers.CarrySpeedRatio : _numbers.PortSpeed;
        }

        private static Vector2 Turn(Vector2 from, Vector2 to, float maxDegrees)
        {
            var turn = Mathf.Clamp(Vector2.SignedAngle(from, to), -maxDegrees, maxDegrees) * Mathf.Deg2Rad;
            var cos = Mathf.Cos(turn);
            var sin = Mathf.Sin(turn);
            return new Vector2(from.x * cos - from.y * sin, from.x * sin + from.y * cos).normalized;
        }
    }
}
