using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// A flyer simulated on another machine. Its owner keeps the truth: hits, refills and teleports
    /// do nothing here.
    /// </summary>
    public sealed class RemoteFlyer : IFlyer, IRemoteBody
    {
        private readonly RemoteTrack _track = new();
        private readonly float _radius;
        private CrewSample _last;

        public RemoteFlyer(PlayerId owner, float radius)
        {
            Owner = owner;
            _radius = radius;
        }

        public PlayerId Owner { get; }

        public Vector2 Position => _track.Position;

        public Vector2 PreviousPosition => _track.PreviousPosition;

        public Vector2 Velocity => _last.Velocity;

        public float Radius => _radius;

        public Vector2 Facing => _last.Facing;

        public FlyerState State => _last.State;

        public bool CanInteract => _last.CanInteract;

        public bool IsDashing => _last.IsDashing;

        public bool IsInvulnerable => _last.IsInvulnerable;

        public float Oxygen => _last.Oxygen;

        public float MaxOxygen => _last.MaxOxygen;

        public float OxygenDrain => 0f;

        public float DashCooldownRemaining => 0f;

        public float DashCooldown => 0f;

        public string TowedPodId => _last.TowedPod;

        public float BottleRestoreLeft => 0f;

        public string CharacterId => CharacterRoster.At(_last.Character);

        public string ToolId => _last.Tool;

        public int ToolLevel => _last.ToolLevel;

        public Vector2 Aim => _last.Aim;

        public bool IsAiming => _last.IsAiming;

        public bool TakeHit(in FlyerHit hit) => false;

        public float RestoreOxygen(float amount) => 0f;

        public void Teleport(Vector2 position)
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
