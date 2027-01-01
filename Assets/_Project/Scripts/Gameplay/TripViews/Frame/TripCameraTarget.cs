using Novent.Core;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The camera follows the local player where it is drawn, between two simulation steps.</summary>
    public sealed class TripCameraTarget : ICameraTarget
    {
        private readonly TripContracts _game;
        private readonly CombatViewSettings _settings;

        // Looked up on first use: the camera rig may register them after this is made.
        private IGameInput _input;
        private IAimProjector _projector;
        private Vector2 _last;

        public TripCameraTarget(TripContracts game, CombatViewSettings settings)
        {
            _game = game;
            _settings = settings;
            _last = game.Map.Current.Spawn;
        }

        public Vector2 Position
        {
            get
            {
                var flyer = _game.Flyers.Local;
                if (flyer != null)
                {
                    _last = Vector2.LerpUnclamped(flyer.PreviousPosition, flyer.Position, _game.Simulation.InterpolationAlpha);
                }
                return _last;
            }
        }

        public Vector2 LookAhead
        {
            get
            {
                if (ViewComfort.Current.IsMotionReduced)
                {
                    return Vector2.zero;
                }
                var slide = SlideToAim();
                return slide != Vector2.zero ? slide : LeanToStation();
            }
        }

        private Vector2 SlideToAim()
        {
            var belt = _game.Gear.Belt;
            if (belt == null ||
                (_input == null && !Services.TryGet(out _input)) || _input.Context != InputContext.Flight ||
                _game.Commands == null || !_game.Commands.Current.IsAiming)
            {
                return Vector2.zero;
            }
            var command = _game.Commands.Current;
            var position = Position;
            var pointer = position + command.StickAimOffset;
            if (command.StickAimOffset == Vector2.zero &&
                ((_projector == null && !Services.TryGet(out _projector)) ||
                !_projector.TryGetPointerOnPlane(_input.PointerPosition, out pointer)))
            {
                return Vector2.zero;
            }
            return AimSlide.Of(
                pointer - position, pointer - _game.Camera.Focus, _game.Camera.HalfView,
                belt.Range + _settings.ReachMargin, _settings.MaxLookAhead);
        }

        private Vector2 LeanToStation()
        {
            var scene = _game.Map.Current;
            return scene?.ReturnArea is Rect airlock
                ? CameraLimits.LeanToStation(Vector2.Distance(Position, airlock.center), _settings)
                : Vector2.zero;
        }
    }
}
