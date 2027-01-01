using Novent.Core.Session;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>Another player on foot, for drawing only.</summary>
    public sealed class RemoteWalker : IRemoteWalker
    {
        private readonly RemoteTrack _track = new();
        private CrewSample _last;

        public RemoteWalker(PlayerId owner)
        {
            Owner = owner;
        }

        public PlayerId Owner { get; }

        public string CharacterId => CharacterRoster.At(_last.Character);

        public string Place => _last.Place;

        public string StationRoom => string.IsNullOrEmpty(_last.StationRoom) ? null : _last.StationRoom;

        public bool IsActive => true;

        public Vector2 Position => _track.Position;

        public Vector2 ReportedPosition => _last.Position;

        public Vector2 PreviousPosition => _track.PreviousPosition;

        public Vector2 Velocity => _last.Velocity;

        public Vector2 Facing => _last.Facing;

        public float StepRate => _last.StepRate;

        public bool CanInteract => false;

        public bool IsDashing => false;

        public bool IsCarrying { get; set; }

        public bool IsMovementEnabled { get; set; }

        public void Enter(IMapGeometry room, Vector2 position, Vector2 facing, WalkPace pace = WalkPace.Station)
        {
        }

        public void Leave()
        {
        }

        public void Hear(in CrewSample sample)
        {
            _last = sample;
            _track.Hear(sample.Position, sample.Velocity);
        }

        public void Step(float deltaTime) => _track.Step(deltaTime);
    }
}
