using Novent.Gameplay.Shared.Cameras;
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
        private readonly ICharacterVisual _body;

        public WalkerView(IWalker walker, ISimulation simulation, ICharacterVisual body)
        {
            _walker = walker;
            _simulation = simulation;
            _body = body;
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
            _body.SetStepRate(_walker.StepRate);
            _body.SetPose(_walker.Velocity == Vector2.zero ? CharacterPose.Idle : CharacterPose.Walk);
        }
    }
}
