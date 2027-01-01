using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Shared.StationViews
{
    /// <summary>Moves a character body with the local walker, and lets the camera follow it. Used in the station and the port.</summary>
    public sealed class WalkerView : ICameraTarget
    {
        private readonly IWalker _walker;
        private readonly ISimulation _simulation;
        private const string Movement = "StationMovement";
        private const string Row = "c1";

        // Long legs step slower than short ones.
        private const float VietCadence = 0.905f;
        private const float NiamhCadence = 1.03f;

        private const float WalkSpeed = 1.4f;
        private const float JogSpeed = 2.3f;

        private readonly ICharacterVisual _body;
        private readonly bool _isLocal;
        private readonly StepCounter _steps = new();
        private readonly float _cadence;
        private readonly float _jogFrom;

        /// <param name="characterId">Null = the local player, who also makes the footstep sounds.</param>
        public WalkerView(IWalker walker, ISimulation simulation, ICharacterVisual body, string characterId = null)
        {
            _isLocal = characterId == null;
            _walker = walker;
            _simulation = simulation;
            _body = body;
            _body.SetSuit(CharacterSuit.Station);
            if (characterId == null && Services.TryGet<ICharacterChoice>(out var choice))
            {
                characterId = choice.LocalCharacterId;
            }
            _cadence = characterId == VisualIds.CharacterNiamh
                ? NiamhCadence
                : VietCadence;
            _jogFrom = (WalkSpeed + JogSpeed) * 0.5f;
            if (Services.TryGet<IContentDatabase>(out var content))
            {
                _jogFrom = (content.Number(Movement, Row, "WalkSpeed") + content.Number(Movement, Row, "MoveSpeed")) * 0.5f;
            }
        }

        /// <summary>Where the body was drawn last, between two simulation steps.</summary>
        public Vector2 Position { get; private set; }

        public Vector2 LookAhead => Vector2.zero;

        public Vector2 Facing => _walker.Facing;

        public void Refresh()
        {
            _body.SetVisible(_walker.IsActive);
            if (!_walker.IsActive)
            {
                return;
            }
            Position = Vector2.Lerp(_walker.PreviousPosition, _walker.Position, _simulation.InterpolationAlpha);
            _body.SetPosition(Position);
            _body.SetFacing(_walker.Facing);

            // A held simulation keeps the last velocity; without this the body runs on the spot behind a dialogue.
            var speed = _simulation.IsPaused ? 0f : _walker.Velocity.magnitude;
            var pose = PoseAt(speed, _jogFrom);
            if (_steps.Step(speed, _walker.StepRate * _cadence, Time.deltaTime) && _isLocal)
            {
                EventBus<FootstepEvent>.Publish(new FootstepEvent(pose == CharacterPose.Jog));
            }
            _body.SetStride(_steps.Phase);
            _body.SetPose(pose);
        }

        public static CharacterPose PoseAt(float speed, float jogFrom)
        {
            if (!StepCounter.IsWalking(speed))
            {
                return CharacterPose.Idle;
            }

            return speed > jogFrom ? CharacterPose.Jog : CharacterPose.Walk;
        }
    }
}
